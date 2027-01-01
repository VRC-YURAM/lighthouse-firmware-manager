# Lighthouse Firmware Manager for SteamVR

**[Download for Windows](https://github.com/VRC-YURAM/lighthouse-firmware-manager/releases/latest/download/Lighthouse-Pixel-3.2.zip)** · [Release notes and checksums](https://github.com/VRC-YURAM/lighthouse-firmware-manager/releases/latest) · [한국어 사용법](#한국어-사용법)

Install Aurora FPGA and Borealis application firmware, check versions, back up a tracker or controller, and restore stock firmware from one Windows wizard. The interface is available in English and Korean.

![Lighthouse Firmware Manager device selection in English](docs/wizard-en.png)

## Supported devices

| SteamVR device | Aurora FPGA | Borealis firmware | Stock recovery |
| --- | --- | --- | --- |
| HTC VIVE Tracker 3.0 | Yes | Yes | Known stock pair |
| HTC VIVE Tracker (2018) | No | Yes | Built-in download or registered backup |
| Tundra Tracker | Yes | Yes | Built-in download or registered backup |
| TG0 eteeTracker SteamVR | Yes | Yes | Registered backup only |
| Valve Index Controller, left or right | Yes | Yes | Known stock pair |
| HTC VIVE Controller (2018) | No | Yes | Registered backup only |

This table describes file selection and recovery paths in version 3.2. First-generation VIVE Trackers and Controllers are unsupported. [Borealis device list](https://github.com/Nyabsi/Borealis#supported-devices) · [Aurora board targets](https://github.com/Nyabsi/Aurora#building)

> [!WARNING]
> This is an unofficial, unsigned utility. Device selection and recovery paths were tested with simulated USB reports and firmware files. Physical firmware writes and recovery have not been verified. An interrupted or incorrect write can leave a device unusable. **Confirm a recovery method before installing anything.**

## Windows quick start

1. Use Windows 10 or 11 with .NET Framework 4.8. Install SteamVR for its updater, then close SteamVR and other VR tools.
2. Extract **Lighthouse-Pixel-3.2.zip** from Releases. Keep `LighthouseWizard.exe` and `AuroraCheck.exe` together. Launch `LighthouseWizard.exe` and click **English** at the top right.
3. Disconnect other VR devices and dongles. Connect one device with a USB data cable. Pick its model or **Auto-detect USB** and check the serial number and side.
4. Choose **Back up device → Full backup** before installing custom firmware. Confirm stock status only if you know the device is still stock. Check that recovery registration succeeded.
5. Choose **Install firmware** and select the official [Aurora ZIP](https://github.com/Nyabsi/Aurora/releases) or [Borealis ZIP](https://github.com/Nyabsi/Borealis/releases). Leave these firmware ZIPs compressed. Review the model, version and targets before starting.
6. Keep power and USB connected. After completion, close the wizard and verify tracking in SteamVR. If a write fails, save the log and investigate before retrying.

**Recovery.** Choose **Restore stock → Load last backup**, or use **Get stock files** where available. Recovery writes the FPGA and main application. It requires a working normal USB connection. An FPGA-only backup cannot restore both regions. The known Borealis 1.0.0 build 1798393128 does not support USB backup in this wizard.

**Privacy.** Keep full BIN files and diagnostic logs private. A registered personal backup requires the same physical device, PC, Windows account and local records in `%LOCALAPPDATA%\Vive3Manager\Stock32`. Registration cannot independently prove that the firmware was factory stock. The wizard checks GitHub for releases and can download firmware. The program ZIP contains no firmware images or device backups.

[Detailed English guide](docs/guide-en.txt) · [Firmware installation guide](https://github.com/Nyabsi/Borealis/wiki/Installing) · [Stock recovery references](https://github.com/Nyabsi/Borealis/wiki/Restoring-your-device)

## 한국어 사용법

**[Windows용 프로그램 다운로드](https://github.com/VRC-YURAM/lighthouse-firmware-manager/releases/latest/download/Lighthouse-Pixel-3.2.zip)** · [한국어 상세 설명서](docs/guide-ko.txt)

LIGHTHOUSE 펌웨어 매니저는 SteamVR 트래커와 컨트롤러의 펌웨어 버전 확인, Aurora·Borealis 설치, 전체 백업, FPGA 진단과 순정 복구를 지원하는 Windows 프로그램입니다.

![한국어 기기 선택 화면](docs/wizard-ko.png)

| 기기 | 설치 가능 펌웨어 | 순정 복구 |
| --- | --- | --- |
| VIVE Tracker 3.0, Valve Index 컨트롤러 좌우 | Aurora + Borealis | 확인된 순정 파일 조합 |
| Tundra Tracker | Aurora + Borealis | 공개 순정본 다운로드 또는 등록한 백업 |
| VIVE Tracker (2018) | Borealis | 공개 순정본 다운로드 또는 등록한 백업 |
| eteeTracker SteamVR | Aurora + Borealis | 등록한 개인 백업만 |
| VIVE Controller (2018) | Borealis | 등록한 개인 백업만 |

> [!WARNING]
> 비공식 프로그램이며 실행 파일에 코드 서명이 없습니다. 모의 USB 응답과 펌웨어 파일로 동작을 시험했습니다. 실기기 기록과 복구는 검증하지 않았습니다. 기록이 중단되거나 잘못된 파일이 설치되면 기기가 작동하지 않을 수 있습니다. **설치 전에 복구 방법을 확보하세요.**

1. Windows 10 또는 11과 .NET Framework 4.8을 권장합니다. SteamVR을 설치한 뒤 SteamVR과 다른 VR 도구를 종료하세요.
2. 릴리스의 **Lighthouse-Pixel-3.2.zip**을 모두 풀고 `LighthouseWizard.exe`를 실행하세요. `AuroraCheck.exe`도 같은 폴더에 두세요. 언어는 오른쪽 위에서 바꿀 수 있습니다.
3. 동글과 다른 VR 장치를 분리하고 기기 한 대만 USB 데이터 케이블로 연결하세요. 모델을 선택하거나 **USB 자동 감지**를 누른 뒤 일련번호와 좌우를 확인하세요.
4. **기기 백업 → 전체 백업**을 먼저 진행하세요. 실제 순정 상태를 알고 있을 때만 복구용 등록을 체크하고 등록 완료 문구를 확인하세요.
5. **펌웨어 설치**에서 지원되는 Aurora 또는 Borealis의 공식 ZIP을 선택하세요. 펌웨어 ZIP은 압축을 풀지 않습니다. 최종 확인 후 작업이 끝날 때까지 USB와 전원을 유지하세요.
6. 복구할 때는 **순정 복구 → 최근 백업 불러오기**를 사용하세요. 지원하는 모델에서는 **공개 순정본 받기**도 가능합니다. 복구 대상은 FPGA와 메인 펌웨어이며 일반 USB 인식이 필요합니다.

개인 백업은 같은 기기, PC, Windows 계정과 `%LOCALAPPDATA%\Vive3Manager\Stock32`의 등록 기록이 필요합니다. 등록만으로 제조사 순정 여부를 증명할 수 없습니다. Borealis 1.0.0 빌드 1798393128에서는 USB 백업을 지원하지 않습니다. 전체 BIN과 진단 로그는 공개하지 마세요. 배포 ZIP에는 펌웨어나 개인 백업이 들어 있지 않습니다.

## Build from source / 소스 빌드

Run `./build.ps1` in PowerShell on Windows with .NET Framework 4.8 installed. Both executables are written to `dist`. Windows PowerShell에서 `./build.ps1`을 실행하면 `dist`에 두 실행 파일이 생성됩니다.

## License and credits / 라이선스와 출처

[MPL-2.0](LICENSE). The USB protocol and flash layout handling adapt Nyabsi’s [backup_tracker.py](https://gist.github.com/Nyabsi/19813eb4c81ca2947fb9064c122ac76c) and [unpack_flash.py](https://gist.github.com/Nyabsi/b066a5c35324c83b7a9a9c97a8b26ed6). Firmware projects and recovery archives are maintained separately by their respective authors.

[Nyabsi/Borealis](https://github.com/Nyabsi/Borealis) · [Nyabsi/Aurora](https://github.com/Nyabsi/Aurora) · [lighthouse_flash_dumps](https://github.com/Nyabsi/lighthouse_flash_dumps) · [Tundra Labs](https://github.com/tundra-labs/HWID_check) · [LighthouseTrackerDumps](https://github.com/ZuwaiiVR/LighthouseTrackerDumps)
