# SubtitlePowerToolsCLI

A command-line utility written in C# (.NET 10.0) for video subtitle stream manipulation, format conversion, Gemini-powered context-aware translation, and timing alignment.

## Motivation & Workflow

This utility is designed to solve a common subtitle synchronization problem:
*   You have a video file (e.g. the movie **"Tears of Steel"**) containing embedded English subtitles (or English SDH) with **perfect timestamps** matching the film's cut.
*   You have a **Polish translation** prepared by a translator, but its timestamps are **imprecise, shifted, or unaligned** with your specific video file.

Instead of tedious manual editing, this tool automates the synchronization workflow in three simple steps:
1.  **Extract**: Pull the high-precision English subtitle track out of the video file.
2.  **Match**: Automatically align the Polish translated text to the English timestamps using local sequence matching (or Gemini AI) and optionally refine it with the fullscreen interactive console UI.
3.  **Embed**: Mux the perfectly synchronized Polish subtitle track back into the video file as an internal track.

*(Note: While the tool is designed to be language-agnostic, Polish is used as the primary example throughout this documentation as it is my mother tongue. Please note that this tool was created primarily for simple tests; therefore, it does not account for specific language characteristics, different writing systems, or timing alignment nuances of other languages during automatic matching).*

### Workflow Diagram

```mermaid
flowchart TD
    Video["Tears_of_Steel_1080p.mkv\n(Embedded English Subtitles)"]
    PlNotSync[/"polish_not_synced.srt\n(Polish text, bad timestamps)"/]
    
    subgraph Tool [SubtitlePowerToolsCLI]
        Extract["extract --strip-sdh"]
        Match["match -i"]
        Embed["embed --lang pol --title Polski"]
    end
    
    EngSrt[/"embeded.srt\n(English text, correct timings)"/]
    PlSync[/"polish_synced.srt\n(Polish text, correct timings)"/]
    FinalVideo["Tears_of_Steel_final.mkv\n(Embedded Polish Subtitles)"]

    Video --> Extract
    Extract -->|"Saves"| EngSrt
    
    EngSrt & PlNotSync --> Match
    Match -->|"Saves"| PlSync
    
    Video & PlSync --> Embed
    Embed -->|"Saves final muxed container"| FinalVideo
    
    style Tool fill:#f9f9f9,stroke:#333,stroke-width:2px
    style Video fill:#d1ecf1,stroke:#0c5460,stroke-width:2px
    style FinalVideo fill:#d4edda,stroke:#155724,stroke-width:2px
```

## Prerequisites
1. **.NET 10.0 SDK** or newer (to compile and run the project).
2. **FFmpeg** and **FFprobe** installed and available in the system `PATH` (required for all video container and stream operations).

## Build & Run
Execute the following commands from the root repository directory:

```bash
# Restore dependencies and build the solution
dotnet build source/SubtitlePowerTools.slnx

# Run the CLI tool (displays help instructions)
dotnet run --project source/SubtitlePowerTools.CLI
```

---

## Command Reference

The utility exposes the following CLI commands:

### 1. `list`
Lists all subtitle streams embedded within a video container (MKV, MP4, etc.).
```bash
subtools list <video-path>
```

### 2. `extract`
Extracts a subtitle track from a video container to an external file.
```bash
subtools extract <video-path> <output-path> [--track <index>] [--use-external] [--strip-sdh]
```
*   `--track, -t`: Specifies the absolute stream index to extract. Defaults to the first subtitle stream found.
*   `--use-external, -e`: If enabled, scans the video's directory for an external subtitle file with the same name (e.g. `.srt`, `.txt`). If found, it copies it directly to `<output-path>` instead of extracting from the container.
*   `--strip-sdh`: If enabled, removes Hearing Impaired (SDH) sound descriptions (e.g. `[grunts]`, `(screams)`) and re-indexes the remaining subtitles to keep the list sequential.

### 3. `embed`
Embeds an external subtitle file into a video container as a new subtitle stream.
```bash
subtools embed <video-path> <subtitle-path> <output-video-path> [--lang <code>] [--title <title>]
```
*   `--lang, -l`: ISO 639-2 language code. Defaults to `pol`.
*   `--title, -t`: Track title metadata. Defaults to `Polish`.

### 4. `remove`
Generates a clean copy of the video container with all subtitle streams stripped out.
```bash
subtools remove <video-path> <output-video-path>
```

### 5. `rename`
Renames or updates the metadata (title or language code) of an existing subtitle track in a video container without re-encoding.
```bash
subtools rename <video-path> <output-path> [--title <title>] [--lang <code>] [--track-index <index>]
```
*   `--title, -t`: New title for the subtitle track (e.g. `Polski`).
*   `--lang, -l`: ISO 639-2 language code (e.g. `pol`).
*   `--track-index, -s`: 0-based index of the subtitle track to rename. Defaults to `0`.

### 6. `convert`
Converts subtitle files between formats and text encodings.
```bash
subtools convert <input-path> <output-path> [--format <format>] [--encoding <enc>] [--fps <fps>] [--strip-sdh]
```
*   `--format, -f`: Output format. Supports `srt`, `microdvd` (or `sub`), `mpl2`, or `tmplayer` (or `tmp`). Auto-detected from the output file extension by default.
*   `--encoding, -e`: Target text encoding. Supports `utf8`, `ansi` (Windows-1250 for Central European/Polish), `unicode` (UTF-16 LE), `unicodebe` (UTF-16 BE), `utf7`, and `ascii`.
    *   *Note on ASCII*: Saving in `ascii` mode **automatically transliterates Polish diacritics** (e.g. `ą` -> `a`, `ł` -> `l`), making it compatible with legacy hardware players.
*   `--fps`: Frame rate used for MicroDVD frame conversions. Defaults to `23.976`.
*   `--strip-sdh`: Removes Hearing Impaired (SDH) captions and re-indexes remaining subtitles.

### 7. `translate`
Translates subtitles using the Google Gemini API with narrative context and character gender awareness.
```bash
subtools translate <input-path> <output-path> --api-key <key> --lang <language> [--model <model>] [--encoding <enc>] [--strip-sdh]
```
*   `--lang, -l` (REQUIRED): Target language to translate into (e.g. `Polish`, `Spanish`, `German`).
*   `--strip-sdh`: Removes Hearing Impaired (SDH) captions before translating.

### 8. `match`
Aligns a translated subtitle file (with mismatched timings or different pacing) to the original reference subtitle file's correct timestamps.
```bash
subtools match <ref-path> <translated-path> <output-path> [--interactive] [--gemini] [--api-key <key>] [--offset <seconds>] [--strip-sdh] [--remove-unmatched]
```
*   `--interactive, -i`: Launches the interactive fullscreen alignment terminal interface (see details below).
*   `--gemini, -g`: Utilizes semantic analysis via Gemini AI to map translated dialogs to correct timestamps.
*   `--offset, -o`: Applies a constant manual timing shift (in seconds) to the translated subtitles before running the alignment.
*   `--strip-sdh`: Strips Hearing Impaired (SDH) subtitles from input files before matching to prevent timing alignment mismatches.
*   `--remove-unmatched`: If enabled, removes unmatched reference subtitles from the output instead of keeping them in the original language.
*   **Plain Text Script Support**: The translated file can be a plain text script or dialogue list with **no timestamps** (one sentence per line). The engine automatically detects this format and assigns virtual proportional timestamps to run sequence-based alignment, syncing raw scripts directly.

---

## Core Engines

### A. Context-Aware Translation (Gemini API)
Direct line-by-line translation often fails because grammatical forms in languages like Polish depend heavily on speaker gender (e.g., the English *"I was happy"* translates to *"Byłem szczęśliwy"* for a male, and *"Byłam szczęśliwa"* for a female).
1.  **Narrative Analysis**: The engine sends a representative sample of dialogue to the Gemini model to analyze the genre, plot, main characters, and their genders, generating a structured JSON profile.
2.  **Context-Aware Batching**: Dialogues are processed in batches of 40 lines. The character gender profile is passed alongside each batch, prompting the LLM to choose the grammatically correct inflections in Polish.

### B. Timing Alignment Matcher
Translated subtitles (e.g. Polish subtitles sourced from a different release) often suffer from time shifts, split/merged lines, or extra metadata (e.g., translator credits like *"Autor: Jan Kowalski"*).
1.  **Needleman-Wunsch Sequence Alignment**:
    *   **Metadata Filtering**: Detects and drops translator credits using a dictionary of Polish credit-related keywords.
    *   **Global Offset Estimation**: Scans for the optimal time shift by clustering time-difference votes between corresponding dialogues.
    *   **Dynamic Programming Alignment**: Maps the Polish dialogue sequence to the English timestamps by optimizing a cost function based on shifted start times, duration, and text length similarity.
2.  **Interactive Fullscreen UI (`Spectre.Console`)**:
    *   Launched with the `-i` flag.
    *   Renders a side-by-side terminal table: English (source times and text) on the left, aligned Polish (translation) on the right.
    *   **Key Bindings**:
        *   `Up` / `Down` / `PageUp` / `PageDown` – Navigate the timeline.
        *   `Q` / `A` – Shift the entire Polish subtitle list up/down globally by 1 index.
        *   `W` / `S` – Shift Polish subtitles up/down locally (from the cursor downward).
        *   `M` – Merge the active Polish line with the next line, pulling up subsequent lines (and expanding display duration to cover the merged sequence).
        *   `X` – Split the active Polish line at a custom point, pushing subsequent lines down.
        *   `E` – Edit the Polish text inline.
        *   `N` – Jump to the next empty/unmatched line.
        *   `U` – Open the unmatched list menu to navigate and translate unmatched subtitles directly.
        *   `Z` – Undo the last operation (reverting subtitle text edits, shifts, splits, merges, and timings).
        *   `Enter` – Save changes and exit.
        *   `Escape` – Discard changes and exit.
