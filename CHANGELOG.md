# Changelog


## 1.14.1

새 앱 아이콘을 적용했습니다. 기기별 표시와 설치 동작은 추가 확인이 필요합니다.

---

Updated app artwork. Installation and device-specific behavior need further verification.

## 1.14.0 (2027-01-02) — 이름 한꺼번에 바꾸기, 여러 개로 붙여넣기 · Rename many at once, paste several copies
**새로 생긴 것**
- **이름 여러 개 바꾸기** 창: 여러 개를 고르고 F2 (또는 Ctrl+M). 왼쪽 단추를 누를 때마다 한 단계씩 쌓이고, '지금 이름 → 새 이름' 이 바로 보입니다. 바뀌는 글자는 색으로, 겹치거나 쓸 수 없는 이름은 바꾸기 전에 표시합니다
  - **단계**: 앞 · 뒤 · 중간에 붙이기, 글자 바꾸기(여러 쌍 · 정규식), 글자 · 괄호 안 · 자리로 지우기, 숫자만 남기기, 번호, 자릿수 맞추기(1 → 001), 대소문자, 빈칸 정리, 빈칸 ↔ 기호, 폴더 이름, 날짜, 확장자, 못 쓰는 글자, %XX 풀기, 맥에서 온 풀린 한글 합치기. 단계는 고치고, 끄고, 차례를 바꾸고, Ctrl+Z 로 되돌립니다
  - **파일 속 정보**로 이름 짓기: 사진의 찍은 날짜 · 카메라, 영상의 크기 · 길이, 음악의 제목 · 가수 · 트랙
  - **글로 고치기**: 새 이름을 글처럼 고치거나 엑셀에서 복사한 목록을 붙여넣기, CSV 로 저장 · 열기. 한 줄만 직접 고쳐도 됩니다
  - 파일 · 폴더를 끌어다 놓기(하위 폴더까지), 이름 · 날짜 · 크기 · 종류순이나 끌어서 정한 순서, 자주 쓰는 단계 저장, 다른 폴더로 옮기거나 복사본으로 만들며 이름 바꾸기
  - **하나라도 안 되면 모두 그대로**: 서로 맞바꾸는 이름도 되고, 있는 파일을 덮지 않습니다. 앱을 껐다 켠 뒤에도 '지난 기록' 에서 되돌리고, 바꾸다 꺼지면 다음에 켤 때 원래 이름으로 돌아갑니다
- **여러 개로 붙여넣기** (Ctrl+Shift+V): 복사한 것을 몇 개든 한 번에. 이름 모양(이름 (1) · 이름_001 · 직접 적기)을 미리 보고, 폴더 하나씩에 나눠 담을 수도 있습니다. 큰 파일은 한 번만 읽어 모두에 쓰고, 복제를 지원하는 드라이브(Windows 11 24H2 의 개발자 드라이브)에서는 Windows 가 바로 복제합니다
- **한 번 더 만들기** (Shift+F5): 바로 옆에 복사본 하나. 누르고 있으면 계속. 여러 개는 오른쪽 클릭 › '복사본 여러 개 만들기'
- **앞에 복사한 것 붙여넣기** (Ctrl+Alt+V): 최근에 복사한 묶음 여덟 개에서 골라 다시 붙여넣습니다 (켜 있는 동안만 기억)
- 같은 것을 거듭 붙여넣으면 묻지 않고 번호를 붙인 복사본이 생깁니다. 이름만 같고 내용이 다른 파일은 전처럼 묻습니다. 같은 폴더 안에서 Ctrl 을 누른 채 끌어도 복사본이 됩니다
- SwiftSearch 결과 · 탐색기 오른쪽 클릭 메뉴 · 알림 영역 아이콘에서도 이름 여러 개 바꾸기. 명령 줄: `rename` · `copies`

**고친 것**
- **폴더를 제자리에 붙여넣으면 그 폴더 안의 파일이 두 배가 되던 것.** 이제 폴더째 '이름 (2)' 가 생깁니다
- 번호를 한 칸씩 미는 것처럼 줄줄이 이어진 이름을 수천 개 바꿀 때 아주 느리던 것

**리눅스**
- 위의 기능이 모두 들어갔습니다. 이름 바꾸기는 왼쪽 메뉴의 화면으로 열립니다. Btrfs · XFS 에서는 복제로 순식간에 복사합니다

---
**New**
- **Rename many** window: choose several items and press F2 (or Ctrl+M). Each button on the left adds one step, and "current name → new name" shows at once. Changed letters are coloured; clashes and impossible names are marked before anything happens
  - **Steps**: add in front, behind or inside, replace (several pairs, regular expressions), remove text, brackets or positions, digits only, numbers, padding (1 → 001), case, tidy spaces, space ↔ sign, folder name, date, extension, forbidden characters, decode %XX, join Korean names that a Mac left split. Steps can be edited, switched off, reordered, and undone with Ctrl+Z
  - Names from **what is inside the file**: date taken and camera of photos, size and length of videos, title, artist and track of music
  - **Edit as text**: change the new names as text or paste a list copied from Excel, save and open CSV. Single rows can be edited directly
  - Drop files and folders (subfolders too), sort by name, date, size or type or drag rows into your own order, save steps you use often, rename while moving to another folder or making copies
  - **All or nothing**: names can be swapped and existing files are never overwritten. Undo it later under History, even after a restart; if the app is cut off while renaming, the next start puts the old names back
- **Paste several copies** (Ctrl+Shift+V): any number at once. See the names beforehand (name (1), name_001 or your own pattern), or put each copy into its own folder. Large files are read once and written to all copies; on drives that can clone (Dev Drive with Windows 11 24H2) Windows clones them right away
- **Duplicate here** (Shift+F5): one copy next to the original; hold it for more. For a number, right-click › Make several copies
- **Paste something copied earlier** (Ctrl+Alt+V): choose from the last eight sets you copied (kept only while the app runs)
- Pasting the same thing again makes a numbered copy without asking. A different file with the same name still asks. Dragging with Ctrl inside one folder makes a copy
- Rename many is also in SwiftSearch results, the File Explorer right-click menu and the tray icon. Command line: `rename`, `copies`

**Fixed**
- **Pasting a folder into the place it came from doubled the files inside that folder.** Now the whole folder becomes "name (2)"
- Renaming thousands of files in a chain (such as shifting numbers by one) was very slow

**Linux**
- All of the above. Renaming opens as a page in the left menu. On Btrfs and XFS copies are instant clones

## 1.13.0 (2027-01-02) — 무엇이 채우는지 보고, 자리 남기고 옮기기 · See what fills a drive, move folders and leave a link
**새로 생긴 것**
- **자리 남기고 옮기기**: 큰 폴더를 다른 드라이브로 옮기고 앞의 자리에는 연결을 남깁니다. 프로그램은 앞의 경로 그대로 쓰고, '공간 › 옮겨 둔 폴더' 에서 언제든 도로 가져옵니다. 다시 읽어 확인하고 양쪽을 견준 뒤에만 원본을 지우며, 도중에 꺼져도 다음에 켤 때 마무리하거나 제자리로 되돌립니다. Windows 폴더 · 문서 같은 특별한 폴더 · OneDrive 폴더는 옮기지 않고 까닭을 알려 줍니다
- **공간** (SwiftMV): 드라이브를 무엇이 채우는지 큰 폴더와 큰 파일부터 보여 주고, 그대로 둘 것 · 지워도 다시 생기는 것 · 옮길 수 있는 것을 알려 줍니다. 보는 것은 읽기만 하고, 지우는 것은 휴지통으로 갑니다
- **이어서 하기**: 전원이 나가거나, 앱이 꺼지거나, 드라이브가 빠져 멈춘 복사 · 이동을 다음에 이어서 합니다. 다 옮긴 것은 내용을 견줘 건너뛰고, 쓰다 만 것만 다시 씁니다
- **남겨 둘 공간**: Windows 드라이브에 늘 남겨 둘 크기를 정합니다 (기본 2 GB, 설정 › 기본값). 모자라면 디스크를 채우기 전에 묻고, 도중에 가득 차면 비운 뒤 그 파일부터 이어서 합니다
- **수상한 이름**: 문서처럼 보이는 프로그램(`견적서.pdf.exe`), 글자 방향을 뒤집어 확장자를 숨긴 이름은 눈에 보이게 그리고 열기 전에 묻습니다
- 작업 결과를 글이나 표(CSV)로 저장. 명령 줄: `space` · `relocate` · `resume` · `--keep-free` · `--report`

**고친 것**
- **다른 드라이브로 옮길 때 복사본이 디스크에 다 적힌 것을 확인한 뒤에만 원본을 지웁니다.** 전에는 바로 지워서, 그 순간 전원이 나가거나 USB 를 뽑으면 파일을 잃을 수 있었습니다. 서버 · 휴대폰 · 압축 파일에서 옮길 때도 같습니다
- 권한(ACL) 복사를 켜도 권한이 복사되지 않던 것
- 드라이브가 빠지면 남은 파일을 하나씩 실패시키지 않고 바로 멈춥니다
- 압축 풀기: 인터넷에서 받은 표시를 풀어낸 파일에도 붙이고, 적힌 것보다 많이 나오거나 드라이브보다 큰 것은 디스크를 채우기 전에 멈추고, 안에 든 연결이 가리키는 폴더의 파일은 건드리지 않습니다. `./` 로 시작하는 tar 에서 하나만 꺼내지 못하던 것도 고쳤습니다
- 서버 · 압축 파일 안의 이름이 일부러 꾸민 것이어도 고른 폴더 밖에는 저장하지 않습니다
- 모음 · 탭 · 서버 목록 · 내 명령을 저장하다가 디스크가 가득 차거나 꺼져도 앞의 목록이 남습니다
- '바뀐 것만' 복사에서 이미 있는 파일까지 셈해 공간이 모자란다고 묻던 것
- **영어 화면에서 이름 칸에 미리 채워진 한글 이름이 화면 글과 같으면 영어로 바뀌어 저장되던 것** (예: 새 폴더 창의 '휴지통' 이 'Recycle Bin' 으로)
- 영어 화면에서 경로 속의 한글 폴더 이름이 영어로 바뀌어 보이던 것

**리눅스**
- 위의 새 기능이 모두 들어갔습니다 (앞의 자리에는 심볼릭 링크를 남김). 드라이브가 빠졌을 때 · 모자란 공간 · 꾸민 이름도 같습니다

---
**New**
- **Move and leave a link**: moves a large folder to another drive and leaves a link in its place. Programs keep using the old path, and you bring it back any time under Space › Moved folders. The original is deleted only after the copy was read back and both sides were compared; if the power fails on the way, the next start finishes the move or puts the folder back. Windows folders, special folders such as Documents, and OneDrive folders are not moved, and you are told why
- **Space** (SwiftMV): shows what fills a drive, largest folders and files first, and says what to leave alone, what comes back by itself and what can be moved. Looking changes nothing; deleting goes to the Recycle Bin
- **Continue**: copies and moves that stopped at a power cut, a closed app or a removed drive go on next time. Finished files are compared and skipped, only half-written ones are written again
- **Space to keep free**: choose how much always stays free on the Windows drive (2 GB at first, Settings › Defaults). You are asked before the disk fills up; if it does fill up, make room and go on from that file
- **Suspicious names**: programs that look like documents (`quote.pdf.exe`) and names that hide their ending by reversing the writing direction are shown as they are, and you are asked before opening them
- Save the result of a job as text or a table (CSV). Command line: `space`, `relocate`, `resume`, `--keep-free`, `--report`

**Fixed**
- **Moving to another drive deletes the original only after the copy has reached the disk.** It was deleted right away, so a power cut or a pulled USB drive at that moment could lose files. The same now holds for moves from servers, phones and archives
- "Copy permissions (ACL)" did not copy any permissions
- When a drive disappears, the job stops at once instead of failing every remaining file
- Extracting: files get the archive's "downloaded from the internet" mark; an archive that unpacks to more than it says, or to more than the drive holds, stops before the disk fills up; files in folders that links inside an archive point to are left alone. Taking single files out of a tar whose names start with `./` works
- Made-up names on a server or in an archive can't save anything outside the folder you chose
- If the disk is full or the power fails while collections, tabs, servers or your own commands are saved, the previous list stays
- "Only changed" copies counted files that were already there and warned about missing space
- **In English, a Korean name already filled into a name box was saved translated if it matched a word of the interface** (the new-folder box turned "휴지통" into "Recycle Bin")
- In English, Korean folder names inside paths were shown translated

**Linux**
- All of the above is in the Linux version too (a symbolic link is left behind)

## 1.12.1 (2027-01-01) — 내 명령의 안전 · Safer own commands
- **직접 만든 명령에 파일 이름을 넣을 때의 보안 문제를 고쳤습니다.** 휴대폰 · 서버 · 압축 파일 · 내려받은 파일의 이름이 일부러 꾸민 것이면, 그 이름의 일부가 프로그램의 옵션이나 명령으로 읽힐 수 있었습니다. 직접 만든 명령의 `{file}` `{files}` `{name}` … 과 '이름을 명령 줄에 넣기' 에만 해당합니다. 이제 이름은 무엇이 들어 있어도 이름 하나로만 전해집니다
- 이름에 따옴표나 줄바꿈이 들어 있으면 (Windows 파일에는 있을 수 없음) 명령 프롬프트로 넘기지 않고 알려 줍니다
- 따옴표로 시작하는 명령 줄 (`"C:\프로그램\도구.exe" "파일 이름"`) 이 실행되지 않던 것을 고쳤습니다
- 업데이트: 릴리스에 적힌 확인 값(SHA-256)과 맞는 파일만 설치합니다. 전에는 관리자 권한일 때만 꼭 있어야 했습니다

---
- **Fixed a security problem with file names in your own commands.** If the name of a file from a phone, a server, an archive or a download was made up on purpose, part of it could be read as an option or a command. This only concerned `{file}`, `{files}`, `{name}` and so on in commands you made yourself, and "Put the name into the command line". A name now always stays one name, whatever it contains
- A name with a quotation mark or a line break (impossible for files on Windows) is not passed to the command prompt; you get a message instead
- Command lines that start with a quotation mark (`"C:\Programs\tool.exe" "file name"`) did not run. Fixed
- Updates: only a file that matches the SHA-256 value of the release is installed. So far this was required only with administrator rights

## 1.12.0 (2027-01-01) — 탐색기 대신 쓰기 · Use instead of File Explorer
- **마지막에 쓰던 모드로 켜집니다.** 창이 여럿이면 마지막에 쓴 창의 모드입니다. 늘 같은 모드나 '켤 때마다 묻기' 는 설정에서 고릅니다. 전에 SwiftCommand 로 시작하게 되어 있었다면 한 번만 '마지막에 쓰던 모드' 로 바뀝니다
- **밖에서 연 폴더 · 파일을 무엇으로 열지 한 번 묻습니다**: SwiftExplorer 또는 SwiftCommand, '다음에도 이렇게 열기' 를 켜 두면 기억합니다 (설정에서 바꿈). 파일이면 그 폴더를 열고 그 파일을 골라 둡니다. 이미 열려 있는 폴더면 그 탭으로 갑니다
- **Windows 탐색기 대신 쓰기** (설정, 모두 꺼진 것이 기본, 내 계정에만, 관리자 권한 없음)
  - 다른 프로그램의 '폴더 열기' 와 Win+E: '열기' 를 이름으로 부르는 프로그램도 이제 SwiftHaul 로 옵니다. 켜기 전에 어떤 값이 무엇으로 바뀌는지 그대로 보여 줍니다
  - 탐색기가 그래도 여는 폴더 창 넘겨받기: 같은 폴더와 고른 파일을 SwiftHaul 에 연 뒤 그 창을 닫습니다. 제어판 · 휴지통 · 휴대폰 · 검색 결과 · 로그인이 필요한 네트워크 · 탭이 여럿인 창 · 파일 고르는 창은 그대로 두고, Shift 를 누른 채 열어도 그대로입니다
  - **SwiftHaul 이 없거나 켜지지 않거나 제때 대답하지 않으면 폴더는 탐색기로 열립니다.** 작업 표시줄과 바탕 화면은 늘 탐색기입니다
  - 되돌리기: 설정의 단추 하나, `swifthaul folders off`, 앱 지우기, 또는 SwiftHaul 이 없어도 Win+R 에서 `%LOCALAPPDATA%\NAMU.LABS\SwiftHaul\SwiftOpen.exe --back`. 앞의 값을 그대로 되돌리고, 그 사이 다른 프로그램이 바꾼 값은 건드리지 않습니다
  - 앞 버전에서 켜 둔 것은 그대로 켜져 있고, 여는 길만 새 방식으로 바뀝니다
- '탐색기로 열기' 가 폴더 열기를 SwiftHaul 로 바꾼 PC 에서 다시 SwiftHaul 로 돌아오던 것을 고쳤습니다

**리눅스**
- 마지막에 쓰던 모드로 켜지고, 밖에서 연 폴더를 무엇으로 열지 한 번 묻습니다. 파일을 주면 그 폴더에서 그 파일을 골라 둡니다
- 기본 파일 관리자로 쓰기: 켜기 전에 바뀌는 한 줄을 보여 주고, 끄면 설정 파일을 처음과 똑같이 되돌립니다. `swifthaul folders on | off`
- AppImage 로 쓸 때 다른 프로그램이 연 폴더가 전해지지 않던 것, 일부 데스크톱(xdg-open)이 SwiftHaul 을 없는 프로그램으로 보던 것을 고쳤습니다

---
- **Starts in the mode you used last.** With several windows, the window used last decides. Choose a fixed mode or "ask every time" in the settings. If it was set to start in SwiftCommand, this changes once to the last mode used
- **Asks once how to open folders and files from outside**: SwiftExplorer or SwiftCommand, remembered while "Do the same next time" is on (change it in the settings). A file opens its folder with the file selected. A folder that is already open gets its tab back
- **Use instead of File Explorer** (settings; everything off by default, your account only, no administrator rights)
  - "Open folder" in other programs, and Win+E: programs that ask for "open" by name now come to SwiftHaul too. You see exactly which values change before you turn it on
  - Take over folder windows that File Explorer still opens: SwiftHaul opens the same folder with the same selection, then closes that window. Control Panel, Recycle Bin, phones, search results, network places that need a sign-in, windows with several tabs and file dialogs stay as they are, and so does anything opened with Shift held down
  - **If SwiftHaul is missing, does not start or does not answer in time, folders open in File Explorer.** The taskbar and the desktop are always File Explorer
  - To undo: one button in the settings, `swifthaul folders off`, removing the app, or without SwiftHaul: Win+R, `%LOCALAPPDATA%\NAMU.LABS\SwiftHaul\SwiftOpen.exe --back`. The earlier values come back exactly; values another program changed in the meantime are left alone
  - What you turned on in an earlier version stays on and only takes the new route
- "Open in Explorer" came back to SwiftHaul on PCs where folders open with SwiftHaul. Fixed

**Linux**
- Starts in the mode used last, and asks once how to open folders from outside. A file opens its folder with the file selected
- Default file manager: shows the one line that changes before you turn it on, and turning it off puts the settings file back exactly as it was. `swifthaul folders on | off`
- As an AppImage, folders opened by other programs did not arrive, and some desktops (xdg-open) took SwiftHaul for a missing program. Fixed

## 1.11.1 (2026-12-27) — SwiftExplorer 가 더 탐색기답게 · SwiftExplorer: closer to Explorer
- **목록 보기**가 탐색기처럼 위에서 아래로 채워지고 옆으로 넘어갑니다. 작은 아이콘 보기와 이제 다릅니다
- **천천히 두 번 눌러 이름 바꾸기**: 고른 파일의 이름을 한 번 더 누르면 됩니다. **새 폴더**(Ctrl+Shift+N)는 묻는 창 없이 바로 생기고 그 자리에서 이름을 적습니다
- 이름을 적는 동안 그 폴더에 다른 파일이 생기거나 사라지면 적던 이름이 없어지던 것을 고쳤습니다 (SwiftCommand 도)
- 파일 이름은 보통 글씨 색입니다. 종류마다 다른 색은 설정에서 켤 수 있습니다
- **왼쪽 칸에 휴대폰 · 서버 · 모음 · 태그**가 따로 나옵니다. 태그는 SwiftHaul 로 붙였거나 찾아본 것이고, 누르면 그 태그가 붙은 파일을 찾습니다
- **작업 표시줄 아이콘을 오른쪽 클릭**하면 고정한 폴더 · 최근 폴더 · 새 창 · 네 모드가 나옵니다 (설정에서 끌 수 있음)
- **두 화면 비교**: 나눈 탭에서 '비교' 를 켜면 한쪽에만 있는 것 · 더 새것 · 더 옛것 · 내용이 다른 것에 색이 붙고, 폴더를 옮기거나 파일이 바뀌면 다시 견줍니다. 다른 것만 골라 바로 복사할 수 있습니다
- **다른 프로그램이 여는 폴더와 Win+E 를 SwiftExplorer 로** 받을 수 있습니다 (설정 → 다른 프로그램이 여는 폴더, 꺼진 것이 기본, 내 계정에만). 끄거나 앱을 지우면 앞의 설정으로 돌아갑니다. 이미 SwiftCommand 로 켜 둔 것은 그대로입니다
- **SwiftExplorer 를 여는 단축키**를 따로 정할 수 있습니다 (정하기 전에는 없음)

**리눅스: SwiftExplorer 첫 단계**
- 네 번째 모드 **SwiftExplorer** 가 리눅스에도 생겼습니다. 보통 파일 관리자와 같은 모습에 탭 · 나누기 · 새 창이 있고, 복사 · 되돌리기 · 휴지통은 SwiftCommand 와 같은 것을 씁니다. `swifthaul explore 폴더`
- **탭**: 새로 · 닫기 · 복제 · 고정 · 이름 · 색 · 끌어 옮기기 · 닫은 탭 다시, 여러 개 골라 함께, 묶음 저장. 다음에 켜면 열어 둔 탭과 창이 돌아옵니다. **떼기**: 탭을 창 밖으로 끌면 새 창, 다시 끌어다 놓으면 탭, 목록 가장자리에 놓으면 나란히. 끌기 어려운 곳에서는 탭의 오른쪽 클릭 메뉴로
- **보기 여덟 가지** (Ctrl+Shift+1 ~ 8), 폴더마다 기억. 그림은 작은 그림으로 보이고, 다른 파일 관리자가 만들어 둔 것이 있으면 그것을 씁니다
- 길과 주소, 이 폴더에서 거르기, 왼쪽에 내 폴더 · 즐겨찾기 · 디스크 · 휴지통과 하위 폴더, 제자리에서 이름 바꾸기, 이름을 적으며 새 폴더 만들기
- **대답이 없는 네트워크 폴더가 창을 멈추지 않습니다** (SwiftCommand 도). 다른 프로그램이 여는 폴더를 SwiftExplorer 로 받을 수 있습니다 (설정, 꺼진 것이 기본, 끄면 앞의 것으로)
- 두 목록이 같은 폴더를 보다가 한쪽이 다른 폴더로 가면, 남은 쪽이 바뀐 것을 알아채지 못하던 것을 고쳤습니다 (SwiftCommand)
- 아직 없는 것: 두 화면 비교, 미리보기 칸, 다른 앱으로 열기 목록, 압축 만들기 · 풀기, 폴더 크기, 태그

---
- **The list view** fills downwards and continues to the side, as in Explorer. It now differs from small icons
- **Rename with a slow second click** on the name of a selected file. **New folder** (Ctrl+Shift+N) appears at once, without a dialog, with its name open for typing
- While you typed a name, a file appearing or vanishing in that folder threw the typed name away. Fixed (in SwiftCommand too)
- File names use the plain text colour. Colours by type can be turned on in the settings
- **Phones, servers, collections and tags** have their own entries on the left. Tags are those you set or searched with SwiftHaul; click one to find the files that carry it
- **Right-click the taskbar icon** for pinned folders, recent folders, a new window and the four modes (can be turned off in the settings)
- **Compare the two views**: turn on Compare in a split tab to colour what is on one side only, newer, older or different. It compares again when you change folder or a file changes. The differences can be selected and copied straight away
- **Folders opened by other programs, and Win+E, can go to SwiftExplorer** (Settings, Folders opened by other programs; off by default, your account only). Turning it off or removing the app restores the earlier settings. If you already use this with SwiftCommand, it stays that way
- **A shortcut of its own for opening SwiftExplorer** (none until you choose one)

**Linux: SwiftExplorer, first stage**
- The fourth mode, **SwiftExplorer**, is now on Linux too. It looks like an ordinary file manager, with tabs, split view and windows; copying, undo and trash are those of SwiftCommand. `swifthaul explore <folder>`
- **Tabs**: new, close, duplicate, pin, name, colour, move by dragging, reopen, choose several, save as a set. Tabs and windows come back at the next start. **Pull out**: drag a tab out of the window for a window of its own, drag it back, or drop it at the edge of a list to see both side by side. Where dragging is difficult, use the tab's right-click menu
- **Eight views** (Ctrl+Shift+1 to 8), remembered per folder. Pictures show as thumbnails; those made by other file managers are used when present
- Path and address, filter in this folder, your folders, bookmarks, disks, trash and subfolders on the left, rename in place, new folder with its name open for typing
- **A network folder that doesn't answer no longer holds up the window** (in SwiftCommand too). Folders opened by other programs can go to SwiftExplorer (in the settings, off by default, turning it off restores the earlier choice)
- When two lists showed the same folder and one moved on, the other no longer noticed changes. Fixed (SwiftCommand)
- Not there yet: comparing the two views, preview pane, open with, making and unpacking archives, folder sizes, tags

## 1.11.0 (2026-12-27) — SwiftExplorer: 탐색기처럼, 탭과 나누기까지 · SwiftExplorer: like Explorer, with tabs and split view
- **네 번째 모드 SwiftExplorer**: 보통 탐색기와 같은 모습입니다. 뒤로 · 앞으로 · 위로, 주소(눌러서 직접 입력), 폴더 안에서 찾기, 새로 만들기 · 잘라내기 · 복사 · 이름 바꾸기, 정렬 · 보기, 왼쪽 폴더 나무, 오른쪽 미리보기, 아래 상태 줄. 안쪽은 SwiftCommand 의 것이라 되돌리기 · 압축 파일 · 서버 · 휴대폰 · 여러 개 이름 바꾸기 · 체크섬도 그대로 됩니다
- **탭**: 새로 열기 · 닫기 · 복제 · 고정 · 이름 · 색 · 끌어서 옮기기 · 닫은 탭 다시 열기, Ctrl · Shift 로 여러 탭을 골라 함께 닫기, 탭 위에 파일 놓기, 묶음으로 저장해 함께 열기. 켤 때 열어 둔 탭과 창이 그대로 돌아옵니다
- **나누기**: 탭 하나에 폴더 둘을 나란히 또는 위아래로 (Ctrl+\). 저마다 지나온 길이 있고, 단추나 Ctrl+F5 · Ctrl+F6 으로 반대쪽에 복사 · 이동하고, 두 목록을 함께 굴릴 수 있습니다
- **떼기**: 탭을 끌어내면 새 창, 다시 끌어다 놓으면 탭, 목록의 가장자리에 놓으면 나란히 보기
- **보기**: 아주 큰 아이콘 · 큰 · 보통 · 작은 아이콘 · 간단히 · 자세히 · 타일 · 내용 (Ctrl+Shift+1 ~ 8). 폴더마다 기억합니다
- 파일 5만 개인 폴더가 0.2초 남짓에 열립니다. 대답이 없는 드라이브나 네트워크 폴더가 창을 멈추지 않습니다 (SwiftCommand 도)
- 켤 때 들어갈 모드로 고를 수 있고, 명령줄은 `swifthaul explore 폴더`, 모드 바꾸기는 Alt+4

---
- **A fourth mode, SwiftExplorer**: looks like the ordinary Explorer. Back, forward and up, address (click to type), search in the folder, new, cut, copy, rename, sort and view, the folder tree on the left, preview on the right, status bar below. Inside it is SwiftCommand, so undo, archives, servers, phones, bulk rename and checksums work the same
- **Tabs**: open, close, duplicate, pin, name, colour, move by dragging, reopen closed ones, choose several with Ctrl or Shift and close them together, drop files onto a tab, save a set and open it together. The tabs and windows you left open come back at the next start
- **Split view**: two folders in one tab, side by side or one above the other (Ctrl+\), each with its own history. Copy or move to the other side with a button or Ctrl+F5 and Ctrl+F6, and scroll both together if you like
- **Pull out**: drag a tab out for a window of its own, drag it back to make it a tab again, drop it at the edge of a list to see both side by side
- **Views**: extra large, large, medium and small icons, list, details, tiles and content (Ctrl+Shift+1 to 8), remembered per folder
- A folder with 50,000 files opens in a little over 0.2 seconds. A drive or network folder that doesn't answer no longer holds up the window (in SwiftCommand too)
- It can be the mode the app starts in, `swifthaul explore <folder>` opens it from the command line, and Alt+4 switches to it

## 1.10.2 (2026-12-27) — 처음 누른 단축키에도 바로 뜨는 찾기 · Search opens at once, also the first time
- **찾기 단축키를 켜진 뒤 처음 누르면 막대나 창이 0.3 ~ 0.5초 늦게 뜨던 것.** 이제 처음에도 바로 뜹니다 (잰 값 0.05초 안쪽). 켜지고 조금 뒤, 보이지 않게 미리 준비해 둡니다
- 준비가 끝나기 전에 눌러도 자리가 먼저 뜨고, 그동안 친 글자는 뒤의 프로그램이 아니라 막대로 들어갑니다
- 색인을 아직 여는 중이면 그렇다고 알려 주고, 미리 쳐 둔 말을 열리는 대로 찾습니다
- 절전 · 잠금에서 돌아왔을 때와 가끔(10분, 배터리로 쓸 때는 30분에 한 번) 필요한 것만 다시 불러 두어 오래 쉰 뒤에도 늦지 않게 합니다. 전체 화면 게임 중에는 하지 않습니다
- 글꼴이 많이 설치된 PC 에서 앱이 조금 더 빨리 켜집니다

**리눅스**
- 찾기 막대를 보이지 않게 미리 만들어 두어 처음 누를 때도 바로 뜹니다. 단축키를 데스크톱 설정에 직접 넣는 경우(포털이 없는 Wayland)에는 앱을 새로 켜지 않는 작은 명령을 씁니다: 잰 값 0.15 ~ 0.2초 → 0.03초 아래. **설정 → 찾기 막대에 나오는 새 명령으로 바꿔 넣어 주세요** (전의 명령도 됩니다)
- 켤 때 나오는 로고에 흰 줄이 뒤엉켜 보이던 것, KDE Plasma 의 작업 표시줄과 앱 메뉴에 아이콘이 비어 보이던 것을 고쳤습니다
- 글자 칸에 커서가 있는 동안 CPU 를 2% 쯤 쓰던 것을 고쳤습니다. 한글 입력기(ibus · fcitx)를 데스크톱이 알려 주지 않아도 찾습니다
- 복사가 대상의 링크를 지나 들어가면 알려 줍니다. 1.10.1 의 파일을 잃을 수 있던 문제들은 리눅스 판에는 없었습니다
- rpm 은 `sudo dnf install ./파일.rpm`

---
- **The first press of the search hotkey after the start showed the bar or window 0.3 to 0.5 seconds late.** It now opens at once the first time too (measured: under 0.05 seconds). It is made ready out of sight shortly after the start
- If you press before that is done, its place shows first, and what you type goes into the bar, not into the program behind
- While the index is still being opened the bar says so, and what you typed is searched as soon as it is ready
- After sleep or unlocking, and now and then (every 10 minutes, 30 on battery), only what is needed is loaded again, so that it isn't late after a long rest. Not while a full-screen game runs
- The app starts a little faster on PCs with many fonts installed

**Linux**
- The search bar is made ready out of sight, so it opens at once, also the first time. Where you enter the shortcut in the desktop's own settings (Wayland without the portal), a small command now asks the running app instead of starting a new one: 0.15 to 0.2 seconds before, under 0.03 now. **Please enter the new command shown under Settings, Search bar** (the old one still works)
- The logo at start is no longer a tangle of white lines, and the icon no longer stays empty in the KDE Plasma task bar and app menu
- A window with the cursor in a text box no longer uses about 2% CPU. The input method (ibus, fcitx) is found even if the desktop does not announce it
- A copy that goes through a link in the target now says so. The faults of 1.10.1 that could lose files were not in the Linux version
- For the rpm: `sudo dnf install ./file.rpm`

## 1.10.1 (2026-12-26) — 파일을 잃을 수 있던 문제들 · Faults that could lose files
**미러, '바뀐 것만' 이동, ADB 로 휴대폰에서 옮기기를 쓴다면 꼭 업데이트해 주세요.**
- **미러**: 대상 안에 다른 폴더를 가리키는 연결(정션 · 심볼릭 링크)이 있고 원본의 그 자리가 진짜 폴더면, 연결 너머의 파일까지 치웠습니다. 이제 그런 연결 너머는 덮어쓰지도 치우지도 않고 알려 줍니다. 고른 대상 폴더 자신은 연결이어도 됩니다
- **'바뀐 것만' 으로 이동**: 크기와 시각이 같으면 내용을 보지 않고 원본을 지웠습니다. 이제 끝까지 견줘 똑같을 때만 지우고, 다르거나 확인할 수 없으면 원본을 남기고 알려 줍니다. '먼저 보기' 에서 '그대로 둠' 으로 고른 것은 원본도 그대로입니다
- **휴대폰에서 이동 (ADB)**: 같은 이름이 있어 건너뛴 파일까지 휴대폰에서 지웠습니다. 이제 건너뛴 것이 있으면 아무것도 지우지 않고, 지울 때도 PC 에 다 들어온 파일만 지웁니다. '새것만' 은 정말 새것일 때만 덮어씁니다
- **휴대폰으로 이동 (ADB)**: 보내다 끊겼을 때, 전부터 있던 같은 크기의 파일을 들어간 것으로 치지 않습니다
- **압축 파일 · 서버의 것과 PC 의 것을 함께 이동**: 압축 파일이나 서버 쪽에서 건너뛴 것을 잊고 그 원본을 지울 수 있던 것
- **같은 파일 찾기**: 겹친 폴더나 연결 때문에 한 파일이 저와 같다고 나오던 것 (하나를 지우면 하나뿐인 파일이 사라짐)
- 이름에 작은따옴표(')가 든 파일을 ADB 로 다루지 못하던 것, 파일이 아주 많을 때 ADB 로 가져오지 못할 수 있던 것
- 미러가 아닌 복사가 대상의 연결을 지나 들어가면 알려 줍니다
- **SwiftSearch**: 이름을 고치는 도중 다른 파일이 바뀌면 고치던 칸이 닫히던 것

---
**If you mirror folders, move with "only changed", or move from a phone over ADB, please update.**
- **Mirror**: when the target held a link (junction or symbolic link) where the source has a real folder, files behind the link were cleaned up as well. Nothing behind such a link is overwritten or removed any more, and you are told. The target folder you choose may itself be a link
- **Moving with "only changed"**: a source with the same size and time was deleted without looking at the contents. It is now compared to the end and deleted only when identical; if it differs or can't be checked, the source stays and you are told. What you set to "Leave" in "Look first" also stays in the source
- **Moving from a phone (ADB)**: files skipped because the name existed were deleted on the phone too. Now nothing is deleted when something was skipped, and only files that arrived completely are removed. "Newer only" overwrites only when the phone's file really is newer
- **Moving to a phone (ADB)**: after a broken connection, a file of the same size that was there before no longer counts as delivered
- **Moving things from an archive or server together with things from this PC** could forget that something was skipped and delete its source
- **Find duplicates** could list one file as a duplicate of itself, through overlapping folders or links (deleting one would have removed the only copy)
- Files with an apostrophe in the name did not work over ADB, and fetching very many files over ADB could fail
- A copy that goes through a link in the target (not a mirror) now says so
- **SwiftSearch**: the box for a new name closed when another file changed while you were typing

## 리눅스 1.10.0 (첫 시험판 · first test version)
- **SwiftHaul 을 리눅스에서도 씁니다.** SwiftSearch · SwiftMV · SwiftCommand 가 한 창에 있고, NowDock L 에서 설치할 수 있습니다. AppImage · deb · rpm · pacman · tar.gz, x64 와 arm64
- **SwiftSearch**: Windows 판과 같은 찾기 말, 모양 A · B, 찾기 막대(파일 · 프로그램 · 셈). 관리자 권한 없이 첫 읽기는 12만 개에 1 ~ 2초, 그 뒤로는 바뀐 것만. 단축키는 X11 에서는 바로, Wayland 에서는 데스크톱이 허락할 때. 안 되는 데스크톱에서는 대신 넣을 명령을 알려 줍니다
- **SwiftMV**: 다 쓴 뒤에만 바꿔치기하고, 이동은 디스크까지 적은 뒤 그대로인 원본만 지웁니다. 권한 · 링크 · 태그 · 빈자리가 그대로 가고, btrfs · xfs 같은 곳에서는 복제로 순식간에 끝납니다. 먼저 보기 · 미러 · 검증 · 자주 쓰는 짝
- **SwiftCommand**: 두 창, 끌어 놓기, 되돌리기, 파일 관리자와 같은 휴지통, 여러 이름 바꾸기, 권한, 링크, 디스크 연결과 꺼내기
- 아직 없는 것: 휴대폰 · 서버(SFTP · FTP · WebDAV) · 압축 파일을 폴더처럼 열기 · 두 폴더 비교 · 탭과 폴더 나무. 여러 배포판에서 화면 없이 시험했고 실제 노트북에서의 확인은 이제부터입니다

---
- **SwiftHaul for Linux.** SwiftSearch, SwiftMV and SwiftCommand in one window, also in NowDock L. AppImage, deb, rpm, pacman and tar.gz for x64 and arm64
- **SwiftSearch**: the same query language as on Windows, looks A and B, and the search bar for files, programs and sums. No admin rights; the first read takes 1 to 2 seconds for 120,000 items, after that only changes are read. The shortcut works at once on X11 and on Wayland when the desktop allows it. Where it doesn't, you get the command to add yourself
- **SwiftMV**: files are swapped in only when completely written, and a move removes only unchanged originals after everything has reached the disk. Permissions, links, tags and sparse files are kept, and on btrfs or xfs copies are instant clones. Look first, mirror, verify and saved pairs
- **SwiftCommand**: two panes, drag and drop, undo, the same trash as your file manager, rename many, permissions, links, mounting and ejecting disks
- Not there yet: phones, servers (SFTP, FTP, WebDAV), opening archives like folders, comparing folders, tabs and the folder tree. Tested on several distributions without a real screen; tests on real laptops start now

## 1.10.0 (2026-12-26) — 맞은 글자가 한 줄로 서는 찾기, 두 개로 보이던 왼쪽 막대 · Matching letters line up, and the doubled side bar
- **고침 — SwiftCommand 에서 '새 작업' 이나 '설정' 을 누르면 왼쪽 막대가 두 개로 나란히 보이고 멈추던 것.** 두 화면을 여는 동안 ADB 로 휴대폰을 찾느라 창이 기다렸고, ADB 가 뒤에 남으면 끝없이 기다렸습니다. 이제 화면이 바로 바뀌고 휴대폰 · USB · 최근 폴더는 찾는 대로 채워집니다
- 끊긴 네트워크 드라이브나 잠든 디스크가 있어도 '내 PC' 와 왼쪽 막대가 멈추지 않습니다. 늦는 드라이브는 '확인 중' 으로 보입니다
- **SwiftSearch 모양 B: 글자 맞춤** — 이름에서 맞은 글자가 모든 줄에서 친 글 바로 아래 한 줄로 서고, 색이 뒤집힌 띠가 그 뒤를 지나갑니다. 글자를 칠 때마다 줄들이 미끄러져 자리를 찾습니다. 초성 · 한/영을 잘못 놓고 친 말 · 별표도 진짜 글자에 맞춥니다
- 막대에서 **Tab** 을 누르면 띠가 열려 고른 파일을 자세히 보여 줍니다. 큰 창으로 가는 것은 Ctrl+Tab (모양 A 는 그대로 Tab)
- 고르는 곳: 설정 › 찾기 단축키, 막대의 ⋯ 단추(F10), 찾기 창의 메뉴. 기본은 지금까지의 모양(A)입니다
- Windows 의 애니메이션 효과를 껐거나 배터리 절약 · 원격 화면이면 움직이지 않고 바로 바뀝니다. 멈춰 있을 때는 아무것도 돌지 않습니다
- 찾기 창의 목록을 훨씬 빠르게 그립니다 (긴 경로를 줄이는 방법을 바꿈)

---
- **Fixed: pressing "New job" or "Settings" in SwiftCommand showed the side bar twice, and the window hung.** Both pages looked for phones over ADB while they opened, and waited forever when ADB stayed in the background. Pages now change at once, and phones, USB drives and recent folders are filled in as they are found
- A disconnected network drive or a sleeping disk no longer holds up This PC and the side bar. Slow drives show "Checking…"
- **SwiftSearch look B, letters line up**: in every row the matching letters stand right below what you type, with a band in opposite colours behind them. Rows glide into place with every key. Korean initial consonants, words typed with the wrong keyboard language and wildcards line up on the real letters
- In the bar, **Tab** opens the band and shows the chosen file in detail. Ctrl+Tab goes to the big window (in look A, Tab still does)
- Choose it in Settings › Search hotkey, with the ⋯ button of the bar (F10) or in the menu of the search window. The look so far (A) stays the standard
- With Windows animation effects off, battery saver on or in a remote session, everything changes at once without movement. Nothing runs while nothing moves
- The list in the search window is drawn much faster (long paths are shortened in a new way)

## 1.9.1 (2026-12-26) — 큰 ZIP 을 비어 있다고 읽던 심각한 문제 · A serious fault with large ZIP files
**ZIP 을 폴더처럼 열어 고친다면 꼭 업데이트해 주세요.** 1.9.0 과 그 앞의 모든 판에 있던 문제입니다.
- **4 GB 를 넘거나 파일이 65,535개를 넘는 ZIP** 이 비어 있는 것으로 보였고, 거기에 파일을 넣거나 지우거나 새 폴더를 만들면 **원래 들어 있던 것이 모두 사라졌습니다.** 이제 바르게 읽고 고칩니다
- 목록이 잘렸거나 개수가 맞지 않는 압축 파일은 '비어 있음' 이 아니라 오류로 알리고, 아무것도 바꾸지 않습니다
- ZIP 을 고칠 때 옆에 새로 만든 뒤 처음부터 끝까지 다시 읽어(이름 · 크기 · CRC) 맞을 때만 바꿔치기합니다. 큰 ZIP 은 그만큼 조금 더 걸립니다. 앞에 붙은 데이터(자동 풀림) · 설명 · 유닉스 권한도 그대로 남습니다
- **검사**: 하나도 확인하지 못했으면 '이상 없음' 이라고 하지 않습니다
- 서로 다른 폴더에서 고른 같은 이름은 하나만 넣지 않고 모두 넣습니다. 압축 파일 안에 같은 이름이 둘이면 풀 때도 둘 다 남깁니다
- 잘린 gz, 이어 붙인 gz, 다 읽히지 않은 tar · 7z 도 알려 줍니다. 압축 파일에서 꺼내지 못한 것은 옮긴 것으로 치지 않습니다
- **SwiftSearch**: NTFS 가 아닌 드라이브나 따로 더한 폴더를 처음 읽는 동안 생긴 파일이 다시 읽을 때까지 나오지 않던 것

---
**If you open ZIP files like folders and change them, please update.** This was in 1.9.0 and every version before.
- **ZIP files over 4 GB or with more than 65,535 entries** looked empty, and adding a file, deleting one or making a folder in them **threw away everything that was inside.** They are now read and changed correctly
- An archive whose list is cut off or does not add up is reported as an error instead of "empty", and is not changed
- Changing a ZIP writes a new file next to it, reads it back completely (names, sizes, CRC) and only then swaps it in. Large ZIP files take a little longer for it. Data in front (self-extracting), the comment and Unix rights are kept
- **Test** no longer says all is well when nothing was checked
- Files with the same name from different folders are all packed instead of just one, and two entries with the same name are both kept when extracting
- Cut or joined gz files and tar or 7z files that could not be read completely are reported. Things that could not be taken out of an archive no longer count as moved
- **SwiftSearch**: files created while a drive without NTFS or an added folder was being read for the first time did not show up until the next full read

## 1.9.0 (2026-12-25) — 옮기기 전에 먼저 보기, 탐색기에서 하던 나머지 · Look before moving, and the rest of Explorer
- **먼저 보기** (SwiftMV): 옮기기 전에 파일 수 · 크기 · 남은 공간과 겹치는 이름을 한눈에 봅니다. 똑같음 · 원본이 새것 · 대상이 새것 · 다름마다, 또는 하나씩 할 일을 정합니다. 본 뒤에 바뀐 것은 덮어쓰지 않고 둘 다 남기고, 되돌리기는 한 번에 됩니다
- **자주 쓰는 짝**: 원본과 대상을 저장해 두고 눌러서 시작합니다. 이동은 늘 먼저 보여 줍니다
- **OneDrive**: 온라인에만 있는 파일을 표시하고, 목록 · 그림 · 해시 · 내용 찾기 때문에 내려받지 않습니다. 안을 읽는 일을 시키면 먼저 묻습니다. 항상 이 PC 에 두기 · PC 공간 비우기
- **최근 파일 · 빠른 실행 · 라이브러리**를 왼쪽과 내 PC 에서
- **정보 고치기**: 제목 · 태그 · 만든 이 · 설명 · 별점을 여러 파일에 한 번에, 되돌리기까지
- **Windows 미리보기**: PDF · 오피스처럼 다른 프로그램이 맡은 파일을 미리보기에서. 따로 된 프로세스라 그 프로그램이 멈추거나 죽어도 SwiftHaul 은 그대로입니다. 인터넷에서 받은 파일은 먼저 묻습니다
- **고르는 칸** · **넓은 줄**(손가락으로 누르고 끌어 굴리기): 보기 메뉴에서
- **다른 프로그램이 여는 폴더 · Win+E 를 SwiftCommand 로**: 설정 › 파일 화면. 꺼진 것이 기본이고, 끄거나 앱을 지우면 앞의 설정으로 돌아갑니다. 설치한 판에서만 됩니다

---
- **Look first** (SwiftMV): before moving, see the number of files, size, free space and clashing names at a glance. Decide per group (identical, source newer, target newer, different) or per file. Anything that changed since you looked is never overwritten, both are kept, and one undo takes it all back
- **Saved pairs**: keep a source and a target and start with a click. Moves always show you first
- **OneDrive**: online-only files are marked and never downloaded by listing, thumbnails, checksums or content search. Anything that reads them asks first. Always keep on this PC, free up space
- **Recent files, quick access and libraries** on the left and under This PC
- **Edit details**: title, tags, author, comments and rating for many files at once, with undo
- **Windows previews** for PDF, Office and other files in the preview area. They run in a process of their own, so a program that hangs or crashes can't take SwiftHaul down. Files from the internet are asked about first
- **Check boxes** and **wide rows** (touch and pan with a finger) in the View menu
- **Folders from other programs and Win+E with SwiftCommand**: Settings › Files. Off by default; switching it off or removing the app brings the earlier settings back. Installed version only

## 1.8.1 (2026-12-25) — 파일을 잃을 수 있던 일들을 고침 · Fixes for ways to lose files
**1.8.0 과 그 앞의 판을 쓰고 있다면 꼭 업데이트해 주세요.** 드물지만 파일을 잃을 수 있던 경우들입니다.
- **미러**(`--mirror`): 원본 폴더 하나를 읽지 못하면(권한 없음 · 디스크가 뽑힘) 대상의 그 폴더가 비워지던 것. 이제 원본을 다 읽지 못하면 아무것도 지우지 않습니다. 대상 안의 연결(정션) 너머도 건드리지 않습니다
- **같은 이름**: 서로 다른 폴더의 같은 이름을 한 폴더로 옮길 때(찾기 결과 · 모음) 덮어쓰기로 하면 하나만 남던 것. 이제 모두 남습니다
- 정션을 지나 자기 자리로 옮기면 사라지던 것, 폴더 연결을 옮기면 가리키던 폴더가 비던 것
- **덮어쓰기**가 중간에 실패하거나 취소되면 있던 파일까지 없어지던 것. 압축 풀기 · 휴대폰에서 가져오기도 같습니다. 복사하는 동안 그 자리에 생긴 파일도 덮어쓰지 않습니다
- **서버 · ZIP · 휴대폰으로 이동**: 보내는 동안 폴더에 넣은 파일이 함께 지워지던 것. 이제 보낸 그대로인 파일만 지웁니다. ZIP 안의 같은 이름은 묻고 바꿉니다
- **휴지통**: 네트워크 드라이브 · USB · 휴지통을 꺼 둔 드라이브에서 '휴지통으로' 라고 하고 바로 지우던 것. 이제 휴지통이 없다고 말하고 묻습니다. 하나가 사용 중이어도 나머지는 지웁니다
- **되돌리기**: 복사하거나 만든 뒤 고친 파일 · 무엇을 더 넣은 폴더는 치우지 않습니다. 멈췄거나 일부 실패한 이동도 되돌립니다. 되돌릴 수 없는 일 뒤에는 말없이 더 앞의 일을 되돌리지 않고 묻습니다
- **두 폴더 맞추기**: 이름으로 거르거나 하위 폴더를 안 볼 때 비교하지 않은 폴더째 지우던 것, 비교한 뒤 바뀐 파일을 덮어쓰거나 지우던 것
- **포맷**: Windows · SwiftHaul · 내 문서가 있는 드라이브와 작업 중인 드라이브는 막고, 드라이브 글자를 직접 쳐야 합니다. 작업 중인 드라이브는 꺼내지 않습니다
- 이름이 아주 긴 큰 파일을 복사하지 못하던 것, 같은 디스크에서 이동할 때 '빼고 복사할 이름' 이 무시되던 것

---
**If you use 1.8.0 or older, please update.** These were rare, but files could be lost.
- **Mirror** (`--mirror`): when a source folder could not be read (no rights, disk pulled), the same folder in the target was emptied. Now nothing is removed unless the whole source was read. Links in the target are never followed
- **Same names**: moving items with the same name from different folders into one folder (search results, collections) with overwrite kept only one of them. Now all are kept
- Files moved onto themselves through a junction disappeared; moving a folder link emptied the folder it pointed to
- **Overwriting** that failed or was cancelled half way destroyed the old file too, also when unpacking and when copying from a phone. A file that appears at the target during a copy is no longer overwritten
- **Move to a server, ZIP or phone**: files put into the folder meanwhile were erased with it. Now only files that were sent and are unchanged are removed. Same names inside a ZIP are asked about
- **Recycle Bin**: on network drives, USB and drives with the bin switched off, "to the Recycle Bin" erased at once. Now you are told there is no bin and asked. One file in use no longer stops the others
- **Undo** leaves files you changed after copying or creating them, and folders you added something to. It also undoes moves that stopped or partly failed. After something that can't be undone it asks instead of quietly undoing an older step
- **Make two folders equal** no longer removes whole folders it did not compare (name filter, no subfolders), and skips files that changed after the comparison
- **Format** is blocked for drives with Windows, SwiftHaul or your documents and for drives in use by a job, and asks you to type the drive letter. Drives in use are not ejected
- Large files with very long names could not be copied; moving within one disk ignored "names to leave out"

## 1.8.0 (2026-12-25) — 탐색기에서 하던 일을 SwiftCommand 에서 · What Explorer does, in SwiftCommand
- **되돌리기(Ctrl+Z) · 다시 하기(Ctrl+Y)**: 복사 · 이동 · 이름 바꾸기 · 새로 만들기 · 지우기를 세 모드 어디서나. 복사를 되돌리면 복사본은 휴지통으로 가고, 자리가 이미 찼으면 덮어쓰지 않고 알려 줍니다. 덮어쓴 파일은 되돌릴 수 없어 미리 말해 줍니다
- **한 창 + 폴더 나무**: 탐색기처럼 쓰고 싶을 때 (보기 메뉴 · 설정 › 파일 화면 › 배치). 도구 줄에 새로 만들기 · 잘라내기 · 복사 · 붙여넣기 · 이름 · 지우기 · 되돌리기 · 보기 · 정렬
- **휴지통**: 폴더처럼 열어 원래 자리로 되살리거나 다른 곳으로 꺼내기
- **묶기**(종류 · 날짜 · 크기 · 첫 글자)와 **폴더마다 기억하는 보기 · 정렬**
- **그림 · 소리 · 문서 정보 열**: 그림 크기 · 찍은 날짜 · 길이 · 가수 · 앨범 · 제목 · 만든 이 · 쪽 · 태그 · 별점
- 새로 만들기 목록 · 연결 프로그램 목록 · 보내기 · 오른쪽 단추로 끌어 고르기 · 잘라낸 것 흐리게 · ISO / VHD 붙이기 · 디스크 꺼내기 · 드라이브 이름 · 포맷
- **SwiftSearch**: `content:` 가 hwp · rtf · pdf 와 Windows 가 읽을 수 있는 옛 문서 안도 찾습니다. `width:` `height:` `dimensions:` `orientation:` `taken:` `length:` `artist:` `album:` `title:` `genre:` `year:` `author:` `pages:` `tag:` `rating:`
- 고친 것: 영어 화면에서 아래 줄의 폴더 이름까지 번역되던 문제

---
- **Undo (Ctrl+Z) and redo (Ctrl+Y)** for copy, move, rename, new and delete, in all three modes. Undoing a copy sends the copies to the Recycle Bin; a place that is taken again is never overwritten, you are told instead. Overwritten files can't be brought back, and you are told before
- **One pane with a folder tree** when you prefer it like Explorer (View menu, or Settings › Files › Layout), with a toolbar for new, cut, copy, paste, rename, delete, undo, view and sort
- **Recycle Bin** opened like a folder: restore to the old place or take out somewhere else
- **Groups** (type, date, size, first letter) and **view and sorting remembered per folder**
- **Columns for picture, audio and document details**: dimensions, date taken, length, artist, album, title, author, pages, tags, rating
- New menu, open with, send to, dragging with the right button, dimmed cut items, mounting ISO / VHD, ejecting discs, drive name, format
- **SwiftSearch**: `content:` also looks inside hwp, rtf, pdf and older documents Windows can read, plus `width:` `height:` `dimensions:` `orientation:` `taken:` `length:` `artist:` `album:` `title:` `genre:` `year:` `author:` `pages:` `tag:` `rating:`
- Fixed: in English the folder name in the bottom line was translated too

## 1.7.1 (2026-12-25) — 색인 서비스를 더 튼튼하게 · A sturdier index service
1.7.0 에서 색인 서비스를 켰다면 설정 › 찾기 색인 › 색인 서비스에서 '새 판으로 바꾸기' 를 눌러 주세요. 옛 판의 서비스에는 묻지 않고 폴더를 훑습니다. 켜지 않았다면 할 일은 없습니다.
- **한도**: 망가졌거나 지어낸 디스크가 메모리나 시간을 끝없이 쓰지 못합니다. 한도를 넘은 드라이브는 폴더를 훑고 설정에 까닭을 보여 줍니다
- 읽지 못한 곳이 있는 디스크에서 그 안의 파일이 '지워진 것' 으로 빠지던 문제를 고쳤습니다
- 서비스는 관리자 묶음에 정말 들어 있는 사용자에게만 답합니다. 한 프로그램이 연결을 붙잡아 다른 물음을 막지 못하고, 다른 프로그램이 서비스의 이름을 가로챌 수 없습니다
- 색인 파일은 나와 관리자만 읽을 수 있습니다 (포터블 판도, 1.7.0 이 만든 파일도)
- 켜기 · 지우기: 실패하면 반쯤 된 서비스를 남기지 않고, 필요한 것보다 많은 권한으로 다시 시도하지 않습니다. 앱 폴더를 다른 사용자도 바꿀 수 있으면 켜기 전에 알려 줍니다
- 명령 `find … -export` 는 이제 명령을 부른 프로그램이 직접 파일을 씁니다. 관리자 권한으로 켠 SwiftHaul 은 보통 권한 프로그램의 찾기 명령을 받지 않습니다

---
If you turned the index service on in 1.7.0, press 'Use the newer version' in Settings › Search index › Index service. The app no longer asks the old service and goes through the folders instead. If you never turned it on, there is nothing to do.
- **Limits**: a broken or made-up disk can no longer use endless memory or time. A drive beyond the limits is read folder by folder, and the settings say why
- Fixed: files in unreadable parts of a disk were dropped from the index as if deleted
- The service only answers users who really are in the Administrators group. One program can't block the others by holding connections, and no other program can take over the service's name
- Only you and administrators can read the index file (portable version and files written by 1.7.0 too)
- Turning on and removing: a failure leaves no half-installed service, and it never tries again with more rights than needed. If other users can change the app's folder you are told first
- The command `find … -export` now writes the file itself. A SwiftHaul started as administrator takes no search commands from normal programs

## 1.7.0 (2026-12-25) — 세 가지 모드와 SwiftSearch · Three modes and SwiftSearch
- **세 가지 모드**: SwiftSearch(찾기) · SwiftMV(복사 · 이동) · SwiftCommand(두 창). 창 위쪽 단추나 Alt+1 · 2 · 3 으로 창을 닫지 않고 바꿉니다. 업데이트한 뒤 한 번 묻고, 그대로 두면 예전처럼 두 창으로 켜집니다. 켤 때마다 묻기 · 마지막 모드로 · 모드마다 시작 메뉴 / 바탕 화면 바로 가기는 설정에서
- **SwiftSearch**: 이름만 치면 모든 드라이브에서 바로 찾습니다. Everything 과 같은 찾기 말, 초성(ㅅㅈ → 사진), 한/영을 잘못 놓고 친 말(dkssud → 안녕), 거르개 · 즐겨 찾는 말 · 찾은 말 기록, 미리보기, 그림으로 보기, 목록 저장(csv · txt · efu · json)과 efu 열기
- **찾기 단축키** (고르기 전에는 꺼져 있음): 큰 창으로 또는 화면 위쪽의 막대로. 막대는 프로그램을 열고 간단한 셈도 합니다. Esc 를 누르면 쓰던 창으로 돌아가고, 전체 화면 게임 중에는 쉽니다. 로그인할 때 함께 켜기는 원할 때만
- **색인**: 권한 없이 폴더를 훑고 그 뒤로는 바뀐 것만 따라갑니다. 색인 서비스를 켜면(관리자 확인 한 번) 이름표를 바로 읽어 몇 초 만에, 열 수 없는 폴더까지. 서비스는 읽기만 하고 이 PC 의 관리자에게만 답하며 앱과 함께 지워집니다
- **Everything 에서 옮겨 오기**: 제외 폴더 · 거르개 · 즐겨찾기 · 단축키를 읽기만 해서 가져옵니다
- 명령 줄 `swifthaul find` (es.exe 와 비슷한 옵션) · `swifthaul start search | mv | command | bar`
- 고친 것: 최대화 · 최소화에서 돌아올 때마다 창이 조금씩 길어지던 문제, 모든 사용자용으로 설치한 앱이 업데이트 때 따로 한 벌 더 깔리던 문제, 이미 켜져 있을 때 다시 켜면 창이 앞으로 오지 않던 문제, 어두운 테마 설정 화면의 흰 스크롤 막대, 화면 배율이 100% 가 아닐 때 첫 창의 제목 표시줄이 내용을 가리던 문제

---
- **Three modes**: SwiftSearch, SwiftMV (copy and move) and SwiftCommand (two panes). Switch with the buttons at the top or Alt+1 · 2 · 3 without closing the window. You are asked once after the update; leave it and the app starts in the two panes as before. Ask every time, last mode used, and Start menu / desktop shortcuts per mode are in Settings
- **SwiftSearch**: type a name and find it on every drive at once. Everything's search language, Korean initial consonants, words typed in the wrong keyboard language, filters, saved searches, history, preview, thumbnails, lists saved as csv, txt, efu or json, and efu files opened
- **Search hotkey** (off until you choose one): as a full window or as a bar near the top of the screen that also starts programs and does sums. Esc returns to the window you were using; it pauses in full-screen games. Starting with Windows only if you want it
- **Index**: goes through the folders without any rights and then only follows changes. With the index service (one administrator prompt) the name table is read directly: seconds, including folders you can't open. The service only reads, answers only administrators of this PC and is removed with the app
- **Bring over from Everything**: excluded folders, filters, bookmarks and the hotkey, by reading only
- Command line `swifthaul find` (options like es.exe) and `swifthaul start search | mv | command | bar`
- Fixed: the window grew a little each time it came back from maximised or minimised; an app installed for all users got a second copy when updating; starting the app again did not bring its window forward; white scroll bars in dark settings; at display scales other than 100 % the first window's title bar covered some content

## 1.6.0 (2026-12-25) — 새 이름 SwiftHaul · New name: SwiftHaul
- **MapNow 의 이름이 SwiftHaul 로 바뀌었습니다.** 설정과 기록은 그대로 이어집니다. 옛 명령 `mapnow` 도 계속 쓸 수 있습니다
- 아이콘 · 시작 애니메이션 · 강조 색을 새로 만들었습니다
- **업데이트한 뒤 다시 켜기** (설정 › 업데이트): 업데이트가 끝나면 쓰던 상태로 다시 켤지 고릅니다
- 켜 둔 탐색기 메뉴 · 보내기 · 끌기 메뉴 · Windows 11 메뉴는 그대로 이어지고 이름만 바뀝니다. 예전에 내보낸 설정 파일도 가져올 수 있습니다

---
- **MapNow is now SwiftHaul.** Your settings and history carry over, and the old `mapnow` command keeps working
- New icon, start animation and accent colour
- **Reopen after an update** (Settings › Updates): choose whether the app comes back the way it was
- The Explorer menu, Send to, drag menu and Windows 11 menu stay on under the new name, and settings files exported before can still be imported

## 1.5.0 (2026-12-23) — 두 창 파일 관리자 · Two-pane file manager
- **파일 화면 (새 첫 화면)**: 왼쪽 '장소'(드라이브 용량 막대 · 즐겨찾기 · 모음 · 서버 · 휴대폰), 두 창과 그 사이 '다리'(복사 · 이동 · 맞바꾸기 · 비교 · 맞추기), 아래 '선반'(미리보기 · 기록 · 작업 · 명령 줄). 탭 · 탭 고정 · 탭 묶음 저장, 위아래로 나누기, 자세히 · 간단히 · 미리보기 그림
- **명령 찾기 (Ctrl+Shift+P)**: 모든 기능을 이름으로 찾아 실행. 고른 파일에 맞는 도구만 위쪽에 나타남. 단축키 바꾸기, 내 명령(프로그램 · PowerShell · 명령 이어 하기 · 별칭)
- **어디든 폴더처럼**: 압축 파일(zip 은 안에 바로 넣고 지우기), SFTP · FTP · FTPS · WebDAV 서버, 휴대폰(MTP · ADB), 레지스트리, 여러 폴더의 파일을 모은 '모음'
- **파일**: 이름 여러 개 바꾸기(미리 보기 · 되돌리기 · 규칙 저장), 찾기(이름 · 글 · 정규식 · 16진 · 크기 · 날짜 · 압축 안), 같은 파일 찾기, 두 폴더 맞추기, 두 파일 비교, 체크섬 만들기 · 확인, 나누기 · 합치기, 압축 · 풀기 · 검사, 속성 · 시간 · 권한 · 링크
- **보기 · 고치기**: 글 · 16진 · 그림 보기(F3), 글 편집기(F4), 줄 정렬 · 줄 끝 · 인코딩 · XML · JSON · Base64, 그림 형식 · 크기 · 돌리기 · 촬영 정보 지우기 · 찍은 날짜, 소리 듣기 · 태그 지우기, 상세 정보 CSV
- 설정 내보내기 · 가져오기, 파일 색 규칙, Windows 도구 바로 열기, `mapnow open <폴더> [반대쪽 폴더]`
- **ADB 전송**: 기기 쪽에서 줄이 끊기면 멈춰 있지 않고 알아채서 빠진 파일만 다시 보냅니다 (최대 3번)
- 왼쪽 메뉴의 아이콘이 비어 보이던 문제를 고쳤습니다

---
- **Files screen (new first screen)**: Places on the left (drive usage bars, favorites, collections, servers, phones), two panes with a "bridge" between them (copy, move, swap, compare, sync), and a shelf below (preview, log, jobs, command line). Tabs, locked tabs, saved tab sets, top/bottom split, details / compact / thumbnails
- **Find a command (Ctrl+Shift+P)**: run anything by name. Tools that fit the selected files appear at the top. Change shortcuts; make your own commands (programs, PowerShell, sequences, aliases)
- **Everything opens like a folder**: archives (add to and delete from zip directly), SFTP, FTP, FTPS and WebDAV servers, phones (MTP, ADB), the registry, and collections that gather files from many folders
- **Files**: bulk rename (preview, undo, saved rules), find (name, text, regex, hex, size, date, inside archives), duplicates, folder sync, file compare, create and verify checksums, split and join, compress / extract / test, attributes, times, permissions, links
- **View and edit**: text, hex and picture viewer (F3), text editor (F4), sort lines, line endings, encodings, XML, JSON, Base64, convert / resize / rotate pictures, remove photo info, date taken, play audio, remove tags, details as CSV
- Export and import settings, file color rules, Windows tools, `mapnow open <folder> [other folder]`
- **ADB transfers**: when a stream breaks on the device, MapNow notices instead of hanging and resends only the missing files (up to 3 times)
- Fixed empty icons in the left menu

## 1.4.0 (2026-12-22) — 부팅 애니메이션 · Startup animation
- **앱을 켤 때 짧은 부팅 애니메이션**: 문서에서 화살표가 빠르게 튀어나갑니다. 이어서 로고 자리에서 원이 열리며 바로 앱 화면이 나옵니다 (약 1.5초)
- **끄기**: 설정 › 화면 의 부팅 애니메이션 항목. 클릭하거나 키를 누르면 그때만 건너뜁니다. Windows 의 애니메이션 효과를 꺼 두었으면 나오지 않습니다

---
- **A short startup animation**: an arrow shoots out of the document, then a circle opens from the logo onto the app (about 1.5 s)
- **Turn it off** with the startup animation switch in Settings › Display. Click or press a key to skip it once. It does not play when animation effects are off in Windows

## 1.3.0 (2026-12-22) — 앱 안에서 업데이트 · In-app updates
- **MapNow 업데이트 창**: 새 버전 확인 → 달라진 점 → 받기 → 설치 → 다시 열기까지 브라우저를 열지 않고 앱 안에서 끝납니다. MapNow 에 맞는 안내가 나오고, '끝낼 때 설치' 와 '이 버전 건너뛰기' 를 고를 수 있습니다
- 설치 권한 요청을 취소하면 앱을 끄지 않고 지금 버전을 그대로 씁니다
- 복사 · 이동이 남아 있으면 업데이트를 시작하지 않습니다

---
- **MapNow update window**: check, read what changed, download, install and reopen without leaving the app or opening a browser. It shows guidance written for MapNow, plus "Install on exit" and "Skip this version"
- Cancelling the administrator prompt now leaves the app running on the current version
- The update will not start while copies or moves remain

## 1.2.1 (2026-12-22) — 깜빡임 · 끊김 고침 · Flicker fixes
- **페이지를 바꿀 때 깜빡이던 것 고침**: 예전에는 덜 그려진 화면이 최대 0.1초 동안 조각조각 보였습니다. 이제 다 그린 뒤 한 번에 바뀝니다
- **창이 사라졌다 나타나지 않음**: 테마 · 언어 · 모니터 배율이 바뀔 때 새 창을 다 그린 뒤 바꿔 끼웁니다. 알림 영역에 있거나 최소화한 창은 저절로 튀어나오지 않고, 다른 프로그램(게임)을 쓰는 중이면 포커스를 가져오지 않으며, 최대화한 창은 그대로 최대화됩니다
- 게임 전체 화면 전환처럼 배율이 잠깐 바뀔 때 여러 번 다시 그리지 않음 · 같은 페이지를 다시 그려도 보던 자리 유지
- **알림 영역 아이콘이 없어졌다 생기지 않음**: 탐색기가 다시 시작되거나 화면 배율이 바뀌어도 아이콘을 다시 넣고 (관리자 권한으로 켠 경우 포함), 끝낼 때 남는 유령 아이콘을 지웁니다

---
- **No more flicker when switching pages**: half-drawn pages used to show for up to 0.1 s; the new page now appears all at once
- **The window no longer vanishes and comes back** when the theme, language or monitor scale changes. Hidden or minimized windows stay put, focus is not taken from the app or game you are using, and maximized windows stay maximized
- Brief scale changes (a game going full screen) no longer redraw the window several times; refreshing a page keeps your scroll position
- **The notification area icon stays**: it is put back when Explorer restarts or the scale changes (also when running as administrator), and no ghost icon is left after exit

## 1.2.0 (2026-12-20) — 휴대폰 ADB 여러 줄 전송 · 작은 파일 더 빠르게
- **휴대폰 · 휴대용 게임기를 ADB 로 (USB 디버깅)**: 파일을 8줄로 나눠 줄마다 tar 흐름으로 동시에 보내고(PC 는 줄마다 다른 코어가 읽고 묶음, 기기도 줄마다 따로 풂) 동시에 가져옴. 안드로이드는 SD 카드에 파일을 하나 만들 때마다 미디어 처리를 기다리는데, 여러 줄이면 그 기다림이 겹침 — Retroid Pocket 5 (Android 13) SD 카드에 작은 파일 5,000개: `adb push` 약 33분 → **2분 3초**, 200개: MTP 16.3초 → **5.7초**. 가져오기 5,000개 5.5초. 수정 시간 보존, 같은 이름 처리(덮어쓰기 · 건너뛰기 · 새것만 · 바뀐 것만 · 이름 바꾸기 · 묻기), 일시정지 · 취소
- MTP 로 고른 휴대폰 위치(mtp:기기\External\…)도 USB 디버깅이 켜져 있으면 저절로 ADB 로. '어디로?' · 새 작업에 **📱 기기 · 내장 저장공간 / SD 카드 (ADB)** 단추와 기기 안 폴더 고르기, 설정 › 휴대폰 (ADB) 에서 끄기 · 줄 수. CLI `adb:/storage/XXXX-XXXX/폴더`, `--streams`, `--mtp`, `mapnow devices` 에 ADB 저장소
- **작은 파일 많은 작업 더 빠르게**: 같은 폴더의 파일을 32개씩 묶어 작업자에게 줌 (작업자들이 한 폴더에 동시에 만들며 서로 기다리던 것을 줄임) — 작은 파일 10만 개 17.9초 → 16.0초

---

- **Phones and handhelds over ADB (USB debugging)**: files are split into 8 streams, each a tar stream sent at the same time (each PC core reads and packs its own stream, and the device unpacks each separately), and brought back the same way. Android waits for media processing every time a file is created on the SD card; several streams overlap that wait — 5,000 small files to a Retroid Pocket 5 (Android 13) SD card: `adb push` about 33 min → **2 min 3 s**; 200 files: MTP 16.3 s → **5.7 s**; bringing 5,000 back takes 5.5 s. Keeps modified times, handles name conflicts, pause and cancel
- Phone locations picked through MTP (mtp:device\External\…) switch to ADB automatically when USB debugging is on. **📱 device · internal storage / SD card (ADB)** buttons and an on-device folder browser in "Where?" and New job; Settings › Phones (ADB) to turn it off or set the number of streams. CLI `adb:/storage/XXXX-XXXX/folder`, `--streams`, `--mtp`, ADB storages in `mapnow devices`
- **Faster with many small files**: files from the same folder are handed to a worker 32 at a time (workers no longer wait on each other creating files in one folder) — 100,000 small files 17.9 s → 16.0 s

## 1.1.0 (2026-12-19) — USB · SD 카드 · 휴대폰
- **휴대폰 · 카메라 (MTP) 로 보내기 · 가져오기**: 드라이브 문자가 없는 기기도 대상 · 원본으로. '어디로?' · 새 작업의 **📱 휴대폰 · 기기…** 로 휴대폰 폴더를 고르고, **휴대폰 · 기기에서…** 로 사진 · 동영상 · DCIM 폴더를 가져옴. Windows 셸 복사 엔진(IFileOperation)으로 일시정지 · 취소 · 같은 이름 처리 · 없는 폴더 만들기까지. 휴대폰에서 복사(Ctrl+C) 한 항목도 'MapNow 로 붙여넣기' 로. CLI 는 `mtp:기기\저장소\폴더` (예: `mapnow copy D:\음악 "mtp:Galaxy S24\내부 저장공간\Music"`), `mapnow devices` 로 목록
- **USB · SD 카드**: '어디로?' · 새 작업에 꽂혀 있는 USB · SD 카드 바로 가기 단추(이름 · 남은 공간 · 파일 시스템), **다 끝나면 안전하게 꺼내기** (`--eject`), FAT32 에 4 GB 넘는 파일을 넣으려 하면 바로 알려 줌 (exFAT · NTFS 로 포맷 안내)

---

- **Send to and from phones and cameras (MTP)**: devices without a drive letter can be the destination or the source. Pick a phone folder with **📱 Phone / device…** in "Where?" and New job, or bring photos, videos and DCIM folders in with **From a phone / device…**. Uses the Windows shell copy engine (IFileOperation) with pause, cancel, name-conflict handling and creating missing folders. Items copied (Ctrl+C) on a phone also work with "Paste with MapNow". CLI: `mtp:device\storage\folder` (e.g. `mapnow copy D:\Music "mtp:Galaxy S24\Internal storage\Music"`), list with `mapnow devices`
- **USB drives and SD cards**: quick buttons for plugged-in USB drives and SD cards (label, free space, file system) in "Where?" and New job, **safely eject when done** (`--eject`), and an immediate explanation when a file over 4 GB can't go onto FAT32 (format as exFAT or NTFS)

## 1.0.0 (2026-12-19) — 첫 판
- **복사 · 이동 엔진**: 훑기와 복사를 동시에 (탐색기처럼 '계산 중' 을 기다리지 않음) · 디스크 종류(SSD · HDD · 네트워크 · 이동식)와 물리 디스크 번호를 알아내 동시성 · 버퍼를 자동으로 · 작은 파일은 여러 작업자가 동시에 Windows CopyFile 로 (Defender 가 '복사본' 으로 알아봐 다시 검사하지 않음) · 큰 파일(8 MB 이상)은 무버퍼(FILE_FLAG_NO_BUFFERING) 읽기 스레드 ↔ 쓰기 스레드 파이프라인, 미리 공간 잡기, 임시 이름으로 쓰고 다 되면 바꾸기 · 같은 HDD 안에서는 읽기 · 쓰기를 64 MB 씩 번갈아 · 같은 볼륨 이동은 이름만 바꾸기 (이미 있는 폴더에 합칠 때도 파일마다 이름 바꾸기)
- **검증**: xxHash64 (기본) · CRC32 — 쓰는 동안 원본 해시, 다 쓴 뒤 무버퍼로 디스크에서 다시 읽어 비교
- **같은 이름**: 묻기 · 덮어쓰기 · 건너뛰기 · 새것만 · 이름 바꾸기 · 바뀐 것만 + '남은 것 모두에 적용'. 읽기 전용 · 숨김 대상도 덮어쓰기
- **실패 처리**: 잠긴 파일 · 네트워크 끊김은 자동으로 다시 시도한 뒤 실패 목록에, '실패한 것 다시' · 목록 복사
- **보존**: 긴 경로(260자 넘게) · 만든 · 수정한 · 접근한 시간 · 속성 · 추가 데이터 흐름(ADS) · 선택하면 권한(ACL) · 폴더 시간과 속성
- **대기열**: 같은 디스크를 쓰는 작업은 차례로, 다른 디스크끼리는 동시에 · 일시정지 · 계속 · 취소 · 보류 · 속도 그래프 · 남은 시간 · 다 끝나면 알림 · 소리 · 절전 · PC 끄기 · MapNow 닫기
- **미러**: 대상을 원본과 똑같이 (바뀐 것만 복사 + 원본에 없는 것은 휴지통으로)
- **탐색기 연결** (현재 사용자, 관리자 권한 없이): 오른쪽 클릭 › MapNow › 복사할 곳 · 이동할 곳 · 이 폴더에 붙여넣기, 폴더 빈 곳 'MapNow 로 붙여넣기' (복사 · 잘라내기 모두), 보내기, 오른쪽 끌기 메뉴 'MapNow 로 여기에 복사 · 이동', **끌어서 놓기 대체** (기본 꺼짐, 켤 때 경고) — MapNowShell.dll(x64), 버전별 사본을 등록해 업데이트 때 잠기지 않음. **Windows 11 첫 오른쪽 클릭 메뉴** (ZipNow 와 같은 IExplorerCommand + 서명된 sparse 패키지, 처음 한 번 UAC)
- 여러 파일을 골라 메뉴를 눌러도 작업 하나로, 이미 켜진 MapNow 가 있으면 그 대기열로
- **CLI**: `mapnow copy` · `move` (`--verify` `--hash` `--mirror` `--purge` `--overwrite|--skip|--newer|--rename|--changed` `-t` `--buf` `--buffered|--unbuffered` `-x` `--retries` `--acl` `--no-times` `--limit` `--quiet` `--json`) · `disk` · `shell on|off|status` · `shell dragdrop on|off`
- 실험실 (기본 꺼짐): 🧪 뒤에서 조용히 복사 · 🧪 속도 제한 · 🧪 다 끝나면 창 닫기
- 처음 설정 마법사 · 심플 다크 / 심플 라이트 (시스템 따름) · 한국어 / English · 자체 업데이트 (사이트 releases.json 먼저) · 버그 리포트

---

- **Copy/move engine**: scanning and copying run together (no "calculating…" wait) · detects SSD, HDD, network and removable drives plus the physical disk and tunes parallelism and buffers automatically · small files are copied by several workers at once through Windows CopyFile (Defender recognises them as copies and doesn't rescan) · big files (8 MB+) go through an unbuffered (FILE_FLAG_NO_BUFFERING) reader thread ↔ writer thread pipeline with preallocation, written under a temporary name and renamed when complete · on the same HDD, reads and writes alternate in 64 MB blocks · same-volume moves are renames (also file by file when merging into an existing folder)
- **Verification**: xxHash64 (default) or CRC32 — the source is hashed while writing, then the copy is read back unbuffered from disk and compared
- **Name conflicts**: ask, overwrite, skip, newer only, rename, changed only + "apply to all"; read-only and hidden targets are overwritten too
- **Failures**: locked files and network drops are retried automatically, then listed; "Retry failed", copy the list
- **Keeps**: long paths (over 260 characters), created/modified/accessed times, attributes, alternate data streams (ADS), optionally permissions (ACL), folder times and attributes
- **Queue**: jobs on the same disk run one after another, different disks at the same time · pause, resume, cancel, hold · speed graph · time left · when done: notification, sound, sleep, shut down or close MapNow
- **Mirror**: make the destination match the source (copy changes only + items not in the source go to the Recycle Bin)
- **Explorer integration** (current user, no admin): right-click › MapNow › Copy to · Move to · Paste into this folder, "Paste with MapNow" on a folder background (copy and cut), Send to, the right-drag menu "Copy / Move here with MapNow", **drag-and-drop replacement** (off by default, warns when turned on) — MapNowShell.dll (x64), registered as a per-version copy so updates are never blocked by a locked file. **Windows 11 main right-click menu** (same IExplorerCommand + signed sparse package as ZipNow, one UAC prompt the first time)
- Selecting many files still makes one job, and an already running MapNow takes it into its queue
- **CLI**: `mapnow copy` · `move` (`--verify` `--hash` `--mirror` `--purge` `--overwrite|--skip|--newer|--rename|--changed` `-t` `--buf` `--buffered|--unbuffered` `-x` `--retries` `--acl` `--no-times` `--limit` `--quiet` `--json`) · `disk` · `shell on|off|status` · `shell dragdrop on|off`
- Labs (off by default): 🧪 copy quietly in the background · 🧪 speed limit · 🧪 close the window when done
- First-run setup wizard · simple dark / simple light (follows the system) · Korean / English · self-update (site releases.json first) · bug report
