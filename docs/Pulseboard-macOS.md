# Pulseboard macOS 실행/배포 안내

대상: MacBook Apple Silicon(`osx-arm64`) 및 Intel Mac(`osx-x64`)

## 빠른 실행

개발 환경에서 바로 실행하려면 macOS 터미널에서:

```bash
bash ./run.sh
```

## 앱 번들 만들기

Apple Silicon MacBook:

```bash
bash ./build-macos.sh --version 0.1.0 --runtime osx-arm64
```

Intel Mac:

```bash
bash ./build-macos.sh --version 0.1.0 --runtime osx-x64
```

Windows PowerShell에서 교차 빌드할 수도 있습니다:

```powershell
.\build-macos.ps1 -Version 0.1.0 -Runtime osx-arm64
```

## 산출물

- 앱 번들: `dist/macos/osx-arm64/Pulseboard.app`
- 압축 파일: `dist/macos/Pulseboard-0.1.0-osx-arm64.zip`

## 첫 실행 체크

1. 압축을 푼 뒤 `Pulseboard.app`을 우클릭하고 `Open`을 선택합니다.
2. 마이크 녹음을 사용할 경우 macOS 권한 팝업에서 허용합니다.
3. 샘플 사운드는 앱 번들의 `Contents/Resources/assets/samples`에도 포함됩니다.
4. 설정, 녹음, 로그는 `~/Library/Application Support/Pulseboard`에 저장됩니다.

## 기능 호환성

- 재생/믹싱/페이드/루프/키 모드: SoundFlow MiniAudio 기반으로 macOS CoreAudio에서 동작합니다.
- 입력 녹음: macOS 마이크 권한이 필요합니다.
- 출력 녹음: macOS 시스템 루프백 대신 Pulseboard 내부 믹스를 직접 WAV로 저장합니다.
- MIDI 입력: RtMidi.Core 기반이며 앱과 함께 네이티브 MIDI 라이브러리를 포함합니다.

## 배포 전 참고

현재 앱은 서명 및 notarization을 하지 않습니다. 외부 배포용 DMG를 만들려면 Apple Developer ID로 codesign/notarytool 과정을 추가해야 합니다.
