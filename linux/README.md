# SwiftHaul 리눅스

.NET 10 + Avalonia 12 (X11, Wayland 는 XWayland). 만들기: `bash NowKit/Linux/build.sh MapNow` (x64 · arm64, AppImage · deb · rpm · pacman · tar.gz).

| 파일 | 내용 |
|---|---|
| `Engine.cs` `Sys.cs` | 복사 · 이동 엔진과 리눅스 호출 |
| `Jobs.cs` `Plan.cs` `Undo.cs` `Ops.cs` | 대기열 · 먼저 보기 · 되돌리기 · 지우기/이름/링크/권한 |
| `Disks.cs` | 연결된 디스크 (`/proc/self/mountinfo`, `/sys`), 연결 · 꺼내기 (`udisksctl`) |
| `Index.cs` `Hub.cs` `Watch.cs` | 찾기 색인을 채우고 지켜보기 (inotify). 찾기 말 · 색인 · 글자 맞춤의 셈은 `../src/Find` 의 같은 파일 |
| `Search.cs` `Lines.cs` | SwiftSearch · 찾기 막대 (모양 A · B) |
| `Command.cs` | SwiftCommand (두 창) |
| `MainWindow.cs` | SwiftMV · 설정 · 물음 창들 |
| `Ex/Tabs.cs` · `Ex/Folder.cs` | SwiftExplorer 의 탭 · 창 · 저장(`ex.json` · `ex-sets.json` · `ex-views.txt`), 폴더 읽기와 멀리 있는 자리 묻기. 그리기 없음, 시험은 `tests/linux/ExTests.cs` |
| `Ex/Explorer.cs` · `ExPane` · `FileView` · `TabStrip` · `Thumbs` | SwiftExplorer 의 화면: 창 하나 · 폴더 하나 · 직접 그리는 목록 · 탭 줄 · 작은 그림 |
| `FileOps.cs` | 파일에 하는 일의 명령 (SwiftCommand 와 SwiftExplorer 가 함께) |
| `Hotkey.cs` | 단축키: X11 은 직접, Wayland 는 포털 `GlobalShortcuts`. 포털이 없으면 데스크톱에 넣을 작은 명령 `~/.local/share/SwiftHaul/bar` (D-Bus `labs.namu.SwiftHaul` `/bar` `Bar(s)`; 앱이 꺼져 있을 때만 `--bar` 로 켬). 막대는 `QuickBar.Prepare` 가 미리 만들어 둠 |
| `FolderApp.cs` | 기본 파일 관리자로 쓰기 (`mimeapps.list` 의 `inode/directory`), 밖에서 연 폴더를 여는 모드 |
| `Commands.cs` | 명령줄 |
| `Shim.cs` | 함께 쓰는 소스가 부르는 Windows 이름의 리눅스판 |

## 파일을 잃지 않게 지키는 것
- 늘 옆에 `이름.xxxxxx.mapnow~` 로 다 쓴 뒤 이름을 바꿈. 덮어쓰기로 정한 것이 아니면 `renameat2(NOREPLACE)`: 복사하는 동안 생긴 파일도 덮지 않음.
- 이동은 모두 복사 → `syncfs` → 그동안 크기 · 시간 · 번호가 그대로인 원본만 지움.
- 이 작업이 쓴 자리는 어떤 규칙이든 다시 덮지 않음. 대소문자를 가리지 않는 디스크(FAT · exFAT · NTFS)에서는 `A.txt` 와 `a.txt` 도 둘 다 남김.
- 폴더 안에 넣는지는 이름이 아니라 실제 폴더(장치 · 번호)로 봄. 링크는 링크로 옮기고 따라가지 않음.
- 목록을 끝까지 읽지 못하면 미러는 아무것도 지우지 않음. 완전히 지울 때 다른 디스크가 연결된 폴더에서 멈춤.
- 휴지통이 없는 곳이면 지우지 않고 물어봄.

## 시험
`tests/linux` 를 `dotnet publish -r linux-x64` 해서 리눅스에서 `./swifttests [이름 일부]`. 다른 디스크가 있어야 하는 것은 `SWIFT_OTHER`(다른 디스크) · `SWIFT_FAT`(FAT32) · `SWIFT_SMALL`(20 MB) 폴더와, 도중에 죽이기는 `SWIFT_EXE`(앱의 자리)를 줌.
화면: `dotnet publish -p:NowShot=true` 한 것을 리눅스에서 `--shot <폴더> --scenes command,search-b,bar,plan,…`.

## Windows 판에 있고 아직 없는 것
휴대폰(adb) · 서버(SFTP · FTP · WebDAV) · 압축 파일을 폴더처럼 열기 · 두 폴더 비교 · 탭과 폴더 나무 · 묶어 보기와 더 많은 열 · 미리보기 그림 · 태그 편집 · 드라이브 포맷 · 검색에서 PDF · hwp 5 의 글과 미디어 정보 · 찾은 목록을 CSV · EFU 로 내보내기 · 체크섬 파일.

**Not there yet, compared with Windows**: phones (adb), servers (SFTP, FTP, WebDAV), opening archives like folders, comparing folders, tabs and the folder tree, grouping and extra columns, thumbnails, tag editing, formatting drives, text inside PDF and hwp 5 files and media details in the search, exporting results as CSV or EFU, checksum files.
