# MusicService

MusicService is a desktop music application built with **C#**, **.NET 10** and **Avalonia UI**. It discovers tracks through external music sources, downloads audio files, builds a local music library, manages playlists and plays local files.

The code is organized around focused subsystems: source parsing, track models, file downloading, library scanning, playlist management, playback, persistence and the desktop interface. The UML diagrams below are placed beside the subsystem they describe instead of being collected in a separate gallery.

[![License: GPL-3.0-only](https://img.shields.io/badge/License-GPL--3.0--only-black.svg)](LICENSE)

## Core subsystems

### 1. Track search

`SearchService` coordinates the search process. It asks the selected `ResponseDataParser` to build a source-specific search URL, uses `HttpService` to retrieve the page and receives the extracted `SearchedTrack` objects. The same service requests lyrics and cover artwork through the HTTP layer. `Parser` converts LRCLIB JSON responses into a `SearchResult`.

![UML class diagram of the search pipeline](docs/diagrams/01-search-pipeline.svg)

[PlantUML source](docs/diagrams/01-search-pipeline.puml)

### 2. Source-specific parsing

`ResponseDataParser` defines the contract for a music source: build its search URL and extract track information from the response. `HitmoResponseDataParser` implements this contract for Hitmo's page structure and creates `SearchedTrack` instances containing the page link, download-button class and cover link.

This separation keeps website-specific selectors outside the search coordinator. A new source can be added as another parser implementation.

![UML class diagram of source-specific parsing](docs/diagrams/02-source-adapters.svg)

[PlantUML source](docs/diagrams/02-source-adapters.puml)

### 3. Track domain models

`BaseTrack` contains the metadata shared by all tracks: name, artist and duration. `SearchedTrack` represents a result returned by an external source and stores the links or selectors needed by the download flow. `DownloadedTrack` represents an audio file available on the local machine and stores its file path, cover bytes and lyrics link.

`DownloadedTrack` equality is based on its file path, allowing the same local file to be recognized across library scans and playlists.

<img src="docs/diagrams/03-track-models.svg" alt="UML class diagram of track domain models" width="480" />

[PlantUML source](docs/diagrams/03-track-models.puml)

### 4. File downloading

`WebDownloader` uses Microsoft Playwright to automate a browser session. It opens the selected track page, locates the download button by its CSS class, waits for the browser download event and saves the suggested filename in the target directory. The method returns the saved file path, which can then be indexed by the local library scanner.

![UML class diagram of the browser download component](docs/diagrams/04-web-downloader.svg)

[PlantUML source](docs/diagrams/04-web-downloader.puml)

### 5. Local music library

`MainPathDataModel` stores the library directory and scans it recursively for supported audio files. TagLib reads each file's metadata and embedded artwork. When a track has no embedded cover, the scanner uses the application's default cover asset. Each recognized file becomes a `DownloadedTrack` containing its path and metadata.

The default library path points to a directory under the application's data directory. The configured path is stored separately so the library location can be changed without changing playlist serialization.

![UML class diagram of local library scanning](docs/diagrams/05-library-scanning.svg)

[PlantUML source](docs/diagrams/05-library-scanning.puml)

### 6. Playlist domain entity

`Playlist` represents a named collection of `DownloadedTrack` objects. It provides operations for adding, removing and replacing tracks, as well as changing the playlist name. Duplicate entries are prevented through the track equality contract.

<img src="docs/diagrams/06-playlist-entity.svg" alt="UML class diagram of the Playlist entity" width="480" />

[PlantUML source](docs/diagrams/06-playlist-entity.puml)

### 7. Playlist management

`PlaylistManager` owns the playlist dictionary and coordinates playlist operations. It creates and deletes playlists, updates their contents and names, and allocates reusable playlist IDs through an ID queue. Changes are persisted through `AppDataService` and its data models.

The local library is represented separately from user-created playlists, while playlist entries refer to local `DownloadedTrack` objects.

<img src="docs/diagrams/07-playlist-manager.svg" alt="UML class diagram of playlist management" width="480" />

[PlantUML source](docs/diagrams/07-playlist-manager.puml)

### 8. Playback control

`PlaybackController` manages the active playlist, selected track and current index. It provides previous/next navigation, shuffle and loop behavior. It delegates file playback to `AudioService` and reacts to the audio service's track-finished and playback-state events.

![UML class diagram of playback control](docs/diagrams/08-playback-controller.svg)

[PlantUML source](docs/diagrams/08-playback-controller.puml)

### 9. Audio output

`AudioService` is responsible for playing a local file. It opens the file through NAudio's `AudioFileReader` and sends audio to the output device created by `WasapiPlayerBuilder`. It also controls pause, stop, seeking and volume, and publishes playback-state and track-finished events.

`PlaybackStopReason` distinguishes user-requested stops and track switches from natural track completion, so the controller can decide whether to advance to another track.

![UML class diagram of audio output](docs/diagrams/09-audio-output.svg)

[PlantUML source](docs/diagrams/09-audio-output.puml)

### 10. Application data initialization

`AppDataService` defines the application's data directory under the current user's local application data folder. It exposes three data model contracts: playlists, playlist indices and the local library path. `InitAppData()` creates the directory and initializes the corresponding data files.

![UML class diagram of application data initialization](docs/diagrams/10-storage-bootstrap.svg)

[PlantUML source](docs/diagrams/10-storage-bootstrap.puml)

### 11. Persistence model implementations

The generic `IDataModel<TData>` contract standardizes initialization, loading and saving. `IPlaylistsDataModel` and `IIndicesDataModel` specialize it for their respective data types. `PlaylistsDataModel` and `IndicesDataModel` implement JSON file access using `System.Text.Json`.

The library path has its own `IMainPathDataModel` contract and `MainPathDataModel` implementation, which also provides the directory-scanning operation described above.

![UML class diagram of persistence contracts and implementations](docs/diagrams/11-storage-implementations.svg)

[PlantUML source](docs/diagrams/11-storage-implementations.puml)

### 12. Desktop startup and MVVM

`Program` starts the Avalonia application. `App` loads application resources and creates `MainWindow`, assigning a `MainViewModel` as its `DataContext`. `MainWindow` contains the XAML interface and window-level behavior, while `ViewModelBase` uses `ObservableObject` from CommunityToolkit.Mvvm as its base class.

![UML class diagram of application startup and MVVM](docs/diagrams/12-desktop-mvvm.svg)

[PlantUML source](docs/diagrams/12-desktop-mvvm.puml)

### 13. Centralized error routing

`NetworkErrorsSystem` provides a central event-based error channel. Services report exceptions together with a `NetworkErrorType`, and the error system routes them to the corresponding event: search, playback, resource loading or lyrics.

![UML class diagram of centralized error routing](docs/diagrams/13-error-routing.svg)

[PlantUML source](docs/diagrams/13-error-routing.puml)

## Data directory

The default application data directory is:

```text
%LOCALAPPDATA%\MusicService\
├── main_path.json
├── playlists.json
├── indices.json
└── tracks/
```

| File or directory | Purpose |
| --- | --- |
| `main_path.json` | Stores the configured local music library path. |
| `playlists.json` | Stores user playlist data and track metadata. |
| `indices.json` | Stores the playlist ID allocation limit. |
| `tracks/` | Default directory for downloaded or otherwise locally available audio files. |

## Project structure

```text
src/
├── Core/
│   ├── Domain/
│   │   └── Tracks/
│   ├── Application/
│   │   ├── SearchService/
│   │   ├── PlaylistManager/
│   │   └── PlaybackController/
│   ├── Audio/
│   ├── Infrastructure/
│   │   ├── Network/
│   │   └── Storage/
│   │       └── DataModels/
│   └── Sources/
│       └── ImplementedParsers/
├── ViewModels/
└── Views/

docs/
└── diagrams/
    ├── 01-search-pipeline.svg / .puml
    ├── 02-source-adapters.svg / .puml
    ├── 03-track-models.svg / .puml
    ├── 04-web-downloader.svg / .puml
    ├── 05-library-scanning.svg / .puml
    ├── 06-playlist-entity.svg / .puml
    ├── 07-playlist-manager.svg / .puml
    ├── 08-playback-controller.svg / .puml
    ├── 09-audio-output.svg / .puml
    ├── 10-storage-bootstrap.svg / .puml
    ├── 11-storage-implementations.svg / .puml
    ├── 12-desktop-mvvm.svg / .puml
    └── 13-error-routing.svg / .puml
```

## Technology stack

| Technology | Role |
| --- | --- |
| **C# / .NET 10** | Application language and runtime. |
| **Avalonia UI** | Desktop UI framework and XAML views. |
| **CommunityToolkit.Mvvm** | Observable ViewModel base classes and MVVM helpers. |
| **NAudio** | Audio file reading and playback. |
| **HtmlAgilityPack** | Parsing HTML returned by music sources. |
| **Microsoft Playwright** | Browser automation for file downloads. |
| **TagLibSharp** | Reading audio metadata and embedded artwork. |
| **System.Text.Json** | JSON persistence and lyrics-response parsing. |
| **HttpClient** | HTTP requests for search pages, lyrics and cover images. |
| **LRCLIB** | External lyrics lookup service. |

## Build and run

The project targets .NET 10. With the .NET 10 SDK installed, run these commands from the project directory:

```bash
dotnet restore
dotnet build
dotnet run
```

## License

MusicService is distributed under the **GNU General Public License v3.0 only** (`GPL-3.0-only`). See [LICENSE](LICENSE).
