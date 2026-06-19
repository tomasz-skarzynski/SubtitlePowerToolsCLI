using System;
using System.Collections.Generic;
using System.Linq;
using Spectre.Console;
using SubtitlePowerTools.Core.Matching;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.CLI.UI
{
    public class InteractiveMatcher
    {
        private readonly List<AlignedPair> _pairs;
        private readonly Stack<UndoState> _undoStack = new();
        private int _cursorIndex = 0;
        private int _scrollOffset = 0;
        private bool _saved = false;

        public InteractiveMatcher(List<AlignedPair> pairs)
        {
            _pairs = pairs;
        }

        public bool Run()
        {
            Console.CursorVisible = false;
            
            while (true)
            {
                Render();

                var keyInfo = Console.ReadKey(true);
                if (keyInfo.Key == ConsoleKey.UpArrow)
                {
                    MoveCursor(-1);
                }
                else if (keyInfo.Key == ConsoleKey.DownArrow)
                {
                    MoveCursor(1);
                }
                else if (keyInfo.Key == ConsoleKey.PageUp)
                {
                    MoveCursor(-15);
                }
                else if (keyInfo.Key == ConsoleKey.PageDown)
                {
                    MoveCursor(15);
                }
                else if (keyInfo.Key == ConsoleKey.E)
                {
                    EditCurrentLine();
                }
                else if (keyInfo.Key == ConsoleKey.M)
                {
                    MergeCurrentLine();
                }
                else if (keyInfo.Key == ConsoleKey.X)
                {
                    SplitCurrentLine();
                }
                else if (keyInfo.Key == ConsoleKey.Q)
                {
                    ShiftGlobal(up: true);
                }
                else if (keyInfo.Key == ConsoleKey.A)
                {
                    ShiftGlobal(up: false);
                }
                else if (keyInfo.Key == ConsoleKey.W)
                {
                    ShiftLocal(up: true);
                }
                else if (keyInfo.Key == ConsoleKey.S)
                {
                    ShiftLocal(up: false);
                }
                else if (keyInfo.Key == ConsoleKey.N)
                {
                    JumpToNextUnmatched();
                }
                else if (keyInfo.Key == ConsoleKey.U)
                {
                    ShowUnmatchedList();
                }
                else if (keyInfo.Key == ConsoleKey.Z)
                {
                    Undo();
                }
                else if (keyInfo.Key == ConsoleKey.Enter)
                {
                    if (AnsiConsole.Confirm("[green]Save aligned subtitles and exit?[/]"))
                    {
                        _saved = true;
                        break;
                    }
                }
                else if (keyInfo.Key == ConsoleKey.Escape)
                {
                    if (AnsiConsole.Confirm("[red]Discard changes and exit?[/]"))
                    {
                        _saved = false;
                        break;
                    }
                }
            }

            Console.CursorVisible = true;
            return _saved;
        }

        private void MoveCursor(int delta)
        {
            _cursorIndex += delta;
            if (_cursorIndex < 0) _cursorIndex = 0;
            if (_cursorIndex >= _pairs.Count) _cursorIndex = _pairs.Count - 1;

            int viewportHeight = Console.WindowHeight - 8;
            if (viewportHeight < 5) viewportHeight = 5;

            if (_cursorIndex < _scrollOffset)
            {
                _scrollOffset = _cursorIndex;
            }
            else if (_cursorIndex >= _scrollOffset + viewportHeight)
            {
                _scrollOffset = _cursorIndex - viewportHeight + 1;
            }
        }

        private void ShiftGlobal(bool up)
        {
            if (_pairs.Count == 0) return;
            SaveState();

            if (up)
            {
                for (int i = 0; i < _pairs.Count - 1; i++)
                {
                    _pairs[i].PlText = _pairs[i + 1].PlText;
                }
                _pairs[^1].PlText = string.Empty;
            }
            else
            {
                for (int i = _pairs.Count - 1; i > 0; i--)
                {
                    _pairs[i].PlText = _pairs[i - 1].PlText;
                }
                _pairs[0].PlText = string.Empty;
            }
        }

        private void ShiftLocal(bool up)
        {
            if (_pairs.Count == 0 || _cursorIndex >= _pairs.Count) return;
            SaveState();

            if (up)
            {
                for (int i = _cursorIndex; i < _pairs.Count - 1; i++)
                {
                    _pairs[i].PlText = _pairs[i + 1].PlText;
                }
                _pairs[^1].PlText = string.Empty;
            }
            else
            {
                for (int i = _pairs.Count - 1; i > _cursorIndex; i--)
                {
                    _pairs[i].PlText = _pairs[i - 1].PlText;
                }
                _pairs[_cursorIndex].PlText = string.Empty;
            }
        }

        private void MergeCurrentLine()
        {
            if (_cursorIndex >= _pairs.Count - 1) return;
            SaveState();

            var current = _pairs[_cursorIndex];
            var next = _pairs[_cursorIndex + 1];

            if (string.IsNullOrEmpty(current.PlText))
            {
                current.PlText = next.PlText;
            }
            else if (!string.IsNullOrEmpty(next.PlText))
            {
                current.PlText = current.PlText + " " + next.PlText;
            }

            current.EngItem.End = next.EngItem.End;

            for (int i = _cursorIndex + 1; i < _pairs.Count - 1; i++)
            {
                _pairs[i].PlText = _pairs[i + 1].PlText;
                _pairs[i].EngItem = _pairs[i + 1].EngItem;
            }
            _pairs[^1].PlText = string.Empty;
        }

        private void SplitCurrentLine()
        {
            var current = _pairs[_cursorIndex];
            if (string.IsNullOrEmpty(current.PlText)) return;
            SaveState();

            Console.CursorVisible = true;
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine($"[yellow]Split subtitle line {_cursorIndex + 1}:[/]");
            AnsiConsole.MarkupLine($"[grey]Original Text: {current.PlText}[/]\n");

            string text1 = AnsiConsole.Ask<string>("Enter [green]First Half[/] of text:", current.PlText);
            string text2 = AnsiConsole.Ask<string>("Enter [green]Second Half[/] of text:", "");

            for (int i = _pairs.Count - 1; i > _cursorIndex + 1; i--)
            {
                _pairs[i].PlText = _pairs[i - 1].PlText;
            }

            if (_cursorIndex + 1 < _pairs.Count)
            {
                _pairs[_cursorIndex + 1].PlText = text2;
            }
            current.PlText = text1;

            Console.CursorVisible = false;
        }

        private void EditCurrentLine()
        {
            var current = _pairs[_cursorIndex];
            SaveState();
            Console.CursorVisible = true;
            
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine($"[yellow]Editing subtitle line {_cursorIndex + 1}:[/]");
            AnsiConsole.MarkupLine($"[grey]Original Text: {current.EngItem.Text}[/]\n");

            string newText = AnsiConsole.Ask<string>("Enter new [green]Translated[/] text:", current.PlText);
            current.PlText = newText;

            Console.CursorVisible = false;
        }

        private void JumpToNextUnmatched()
        {
            for (int i = _cursorIndex + 1; i < _pairs.Count; i++)
            {
                if (string.IsNullOrEmpty(_pairs[i].PlText))
                {
                    MoveCursor(i - _cursorIndex);
                    return;
                }
            }
            for (int i = 0; i < _cursorIndex; i++)
            {
                if (string.IsNullOrEmpty(_pairs[i].PlText))
                {
                    MoveCursor(i - _cursorIndex);
                    return;
                }
            }
        }

        private void ShowUnmatchedList()
        {
            Console.CursorVisible = true;
            while (true)
            {
                AnsiConsole.Clear();
                var unmatched = _pairs.Where(p => string.IsNullOrEmpty(p.PlText)).ToList();
                if (unmatched.Count == 0)
                {
                    AnsiConsole.MarkupLine("[green]No unmatched subtitles found! All lines have matched translations.[/]");
                    AnsiConsole.MarkupLine("\nPress any key to return...");
                    Console.ReadKey(true);
                    break;
                }

                var prompt = new SelectionPrompt<string>()
                    .Title($"[yellow]Unmatched Subtitles ({unmatched.Count} remaining):[/]")
                    .PageSize(15)
                    .MoreChoicesText("[grey](Move up and down to see more)[/]");

                var itemMap = new Dictionary<string, AlignedPair>();
                foreach (var pair in unmatched)
                {
                    var display = $"#{pair.EngItem.Index} [{FormatTime(pair.EngItem.Start)}]: {pair.EngItem.Text.Replace(Environment.NewLine, " ")}";
                    if (display.Length > Console.WindowWidth - 6 && Console.WindowWidth > 10)
                    {
                        display = display.Substring(0, Console.WindowWidth - 10) + "...";
                    }
                    prompt.AddChoice(display);
                    itemMap[display] = pair;
                }
                const string backOption = "[bold red]< Back to Main View >[/]";
                prompt.AddChoice(backOption);

                var choice = AnsiConsole.Prompt(prompt);
                if (choice == backOption)
                {
                    break;
                }

                if (itemMap.TryGetValue(choice, out var selectedPair))
                {
                    AnsiConsole.Clear();
                    AnsiConsole.MarkupLine($"[yellow]Translate subtitle #{selectedPair.EngItem.Index}:[/]");
                    AnsiConsole.MarkupLine($"[grey]Time: {FormatTime(selectedPair.EngItem.Start)} --> {FormatTime(selectedPair.EngItem.End)}[/]");
                    AnsiConsole.MarkupLine($"[bold white]Original: {selectedPair.EngItem.Text}[/]\n");
                    
                    var translation = AnsiConsole.Ask<string>("Enter [green]Translated[/] text (or press Enter to keep empty):", "");
                    if (!string.IsNullOrWhiteSpace(translation))
                    {
                        SaveState();
                        selectedPair.PlText = translation;
                        int idx = _pairs.IndexOf(selectedPair);
                        if (idx >= 0)
                        {
                            _cursorIndex = idx;
                            MoveCursor(0);
                        }
                    }
                }
            }
            Console.CursorVisible = false;
        }

        private void SaveState()
        {
            var state = new UndoState
            {
                PlTexts = _pairs.Select(p => p.PlText).ToList(),
                EngItems = _pairs.Select(p => p.EngItem.Clone()).ToList()
            };
            _undoStack.Push(state);
        }

        private void Undo()
        {
            if (_undoStack.Count > 0)
            {
                var prevState = _undoStack.Pop();
                for (int i = 0; i < _pairs.Count && i < prevState.PlTexts.Count; i++)
                {
                    _pairs[i].PlText = prevState.PlTexts[i];
                    _pairs[i].EngItem = prevState.EngItems[i];
                }
            }
        }

        private void Render()
        {
            AnsiConsole.Clear();

            var header = new Rule("[bold cyan]Subtitle Power Tools - Interactive Matcher[/]");
            header.Justification = Justify.Left;
            AnsiConsole.Write(header);

            AnsiConsole.MarkupLine("[grey]Controls: [/][yellow]Up/Down[/] Move Cursor | [yellow]PageUp/PageDown[/] Scroll Fast | [yellow]N[/] Next Unmatched | [yellow]U[/] List Unmatched | [yellow]Z[/] Undo");
            AnsiConsole.MarkupLine("[grey]Shifting: [/][yellow]Q/A[/] Shift Translated Globally (Up/Down) | [yellow]W/S[/] Shift Translated Locally (Up/Down from cursor)");
            AnsiConsole.MarkupLine("[grey]Editing:  [/][yellow]E[/] Edit line | [yellow]M[/] Merge with next | [yellow]X[/] Split line");
            AnsiConsole.MarkupLine("[grey]Exit:     [/][green]Enter[/] Save & Exit | [red]Escape[/] Discard & Exit\n");

            var table = new Table().Expand().Border(TableBorder.Rounded);
            table.AddColumn(new TableColumn("[bold]Index[/]").Width(6).Centered());
            table.AddColumn(new TableColumn("[bold]Timestamps[/]").Width(22).LeftAligned());
            table.AddColumn(new TableColumn("[bold]Original Subtitle (Timings)[/]").Width(45));
            table.AddColumn(new TableColumn("[bold]Translated Subtitle (Matched)[/]").Width(45));

            int viewportHeight = Console.WindowHeight - 8;
            if (viewportHeight < 5) viewportHeight = 5;

            int endIdx = Math.Min(_pairs.Count, _scrollOffset + viewportHeight);

            for (int i = _scrollOffset; i < endIdx; i++)
            {
                var pair = _pairs[i];
                bool isCursor = (i == _cursorIndex);

                string idxStr = isCursor ? $"[yellow]>[/] {pair.EngItem.Index}" : pair.EngItem.Index.ToString();
                string timeStr = $"{FormatTime(pair.EngItem.Start)} --> {FormatTime(pair.EngItem.End)}";
                
                string engText = pair.EngItem.Text.Replace(Environment.NewLine, " ");
                string plText = pair.PlText.Replace(Environment.NewLine, " ");

                if (isCursor)
                {
                    idxStr = $"[bold yellow]{idxStr}[/]";
                    timeStr = $"[bold yellow]{timeStr}[/]";
                    engText = $"[bold yellow]{engText}[/]";
                    plText = $"[bold yellow]{plText}[/]";
                }
                else
                {
                    if (string.IsNullOrEmpty(pair.PlText))
                    {
                        plText = "[red]<unmatched / empty>[/]";
                    }
                    else
                    {
                        plText = $"[green]{plText}[/]";
                    }
                }

                table.AddRow(idxStr, timeStr, engText, plText);
            }

            AnsiConsole.Write(table);
            
            int unmatchedCount = _pairs.Count(p => string.IsNullOrEmpty(p.PlText));
            AnsiConsole.MarkupLine($"[grey]Line {(_cursorIndex + 1)} of {_pairs.Count} | Viewport showing {_scrollOffset + 1}-{endIdx} | Unmatched: {unmatchedCount}[/]");
        }

        private string FormatTime(TimeSpan t)
        {
            return $"{t.Minutes:D2}:{t.Seconds:D2},{t.Milliseconds:D3}";
        }
    }

    public class UndoState
    {
        public List<string> PlTexts { get; set; } = new();
        public List<SubtitleItem> EngItems { get; set; } = new();
    }
}
