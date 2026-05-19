# Pulseboard 사용자 설명서 (v0.1.x)

최종 업데이트: 2026-03-28  
대상: Windows 사용자 / 라이브 퍼포먼스, 방송, 프레젠테이션 운용자

## 1. Pulseboard란?

Pulseboard는 키보드와 MIDI를 이용해 오디오 샘플을 즉시 트리거하는 데스크톱 사운드보드 앱입니다.  
핵심 목표는 빠른 반응, 다중 동시 재생, 키맵 저장/불러오기, 라이브 상황에서의 안정적 운용입니다.

## 2. 설치

설치 파일 위치:

`C:\Users\103so\Desktop\sound\dist\installer\Pulseboard-Setup-0.1.0.exe`

설치 방법:

1. 설치 파일 실행
2. 설치 완료 후 자동 실행 또는 바탕화면/시작 메뉴의 `Pulseboard` 실행
3. 설치 경로(기본): `%LocalAppData%\Programs\Pulseboard`

## 3. 첫 실행 체크리스트

1. `Master` 볼륨을 0.5~1.0 정도로 시작
2. 샘플 키맵 열기: `Open Keymap` → `examples/demo.keymap` 또는 설치 후 `examples/demo.keymap`
3. `Q/W/E/R` 키로 기본 동작 확인
4. `Escape`로 즉시 전체 정지(Panic) 확인

## 4. 화면 구성

상단 Toolbar:

- `New Keymap`, `Open Keymap`, `Save`, `Save As`
- `Save With Sounds` (키맵+샘플 복사 포터블 세트)
- `New Instance` (앱 다중 실행)
- `Print Keymap`, `Help`, `About`
- `Output Rec On/Off`, `Master` 볼륨

중앙 Keyboard:

- 88키를 `Main / Navigation / Numpad` 3섹션으로 표시
- 파일 드래그 앤 드롭으로 키 할당
- 키 상태색으로 재생/루프/소모 상태 확인

하단 Key Detail:

- 선택 키의 라벨/색상/키모드/오프셋/루프/페이드/MIDI/플레이리스트 편집
- Waveform 미리보기 + seek
- 스크롤 지원 (작은 해상도에서도 잘리지 않음)

## 5. 기본 운용

### 5.1 키에 사운드 할당

1. 파일 탐색기에서 오디오 파일 선택
2. 원하는 키 위로 드롭
3. 여러 파일을 한 키에 동시에 드롭하면 해당 키부터 연속 배치

지원 포맷(환경 코덱 의존):

- wav, aiff, mp3, flac, m4a/aac, ogg, wma, ape 등

### 5.2 키 트리거

- 키보드 `keydown` 시 트리거
- 키 모드에 따라 `keyup`에서 정지/페이드/일시정지 처리

### 5.3 저장/불러오기

- 저장 형식: `.keymap` (UTF-8 JSON)
- `Save With Sounds`: 선택 폴더에 키맵과 사용 샘플을 함께 내보냄

## 6. Key Mode 상세

현재 제공 모드:

- `Sustain`: 누를 때마다 새 인스턴스 추가 재생
- `Restart`: 현재 인스턴스를 끊고 처음부터 재생
- `Kill`: 해당 키 재생 인스턴스 즉시 정지
- `KillHold`: 누르는 동안 재생, 떼면 정지
- `Fade`: 정지 상태에서 누르면 재생, 재생 중 다시 누르면 페이드아웃 정지
- `FadeHold`: 누르면 재생, 떼면 페이드아웃 정지
- `Mute`: 음량만 mute/unmute 토글
- `MuteHold`: 누르는 동안만 audible
- `Pause`: pause/unpause 토글
- `PauseHold`: 누르는 동안 진행, 떼면 pause

## 7. Fade 정확한 동작

`Fade Out (sec)`는 **“트리거한 지금 시점부터”** 줄어듭니다.  
예시: `1.0`이면 페이드아웃 시작 시점부터 1초 동안 감쇠 후 정지합니다.

입력 팁:

1. `Fade In (sec)` 또는 `Fade Out (sec)`에 숫자 입력 (`0.08`, `0.25`, `1`)
2. `Enter`를 눌러 값 확정
3. 입력칸 포커스가 해제되고, 이후 키 입력은 사운드 트리거로 동작

## 8. 오프셋/루프

- `Start Offset (samples)`: 시작 샘플 위치
- `End Offset (samples)`: 종료 샘플 위치
- `Loop`: 해당 구간 반복 재생
- Waveform 클릭 시 현재 재생 위치 seek

## 9. Channels Meter

표시 항목:

- Key Label, Sound Name, 진행바, 시간
- `Kill` 버튼으로 개별 인스턴스 정지
- 시간 버튼 클릭으로 elapsed/remaining 전환

## 10. Playlist 사용법

1. 비어 있는 키 선택
2. 하단 Playlist Editor에서 모드 선택
3. 여러 키 선택 후 `+ Add Selected`
4. Playlist 키를 눌러 큐 실행

모드:

- `Sequential`: 순차 실행
- `Simultaneous`: 동시 실행
- `StepThrough`: 누를 때마다 다음 항목 실행

## 11. MIDI

현재 동작:

- MIDI Note On/Off 입력 수신
- 키별 Note 할당 시 트리거/해제 동작

설정:

- Key Detail의 `MIDI Note` 입력

## 12. 녹음

입력 녹음:

- 마이크/라인 입력을 WAV로 캡처

출력 녹음:

- Toolbar의 `Output Rec On/Off`로 마스터 출력 캡처
- 저장 위치: `%LocalAppData%\Pulseboard\recordings`

## 13. 단축키

- `Escape`: All Kill (Panic)
- `Backspace/Delete`: 낮은 우선순위 정지
- `Ctrl/Cmd + Shift + Backspace/Delete`: 전체 페이드아웃
- `Ctrl/Cmd + Shift + Q`: Queue Kill
- `Ctrl/Cmd + Shift + R`: 출력 녹음 토글
- `Ctrl/Cmd + Shift + 1`: Limit 1 Play 리셋

## 14. 다중 인스턴스

`New Instance` 클릭 시 독립 창으로 새 실행본을 띄웁니다.  
각 인스턴스는 서로 다른 키맵/장치 운용이 가능합니다.

## 15. 로그와 인쇄

로그:

- `%LocalAppData%\Pulseboard\logs\activity.log`
- `%LocalAppData%\Pulseboard\logs\activity.jsonl`

인쇄 내보내기:

- `Print Keymap` 클릭 시 텍스트 형식으로 키맵 레이아웃 내보내기

## 16. 트러블슈팅

### 16.1 키맵 열기에서 경로 오류가 뜰 때

- 최신 실행 스크립트(`run.ps1`)로 실행
- 일반 PC에서는 `-SandboxCompat` 옵션 사용하지 않기

### 16.2 Fade 값이 반영되지 않는 것처럼 보일 때

1. 키 모드를 `Fade` 또는 `FadeHold`로 설정했는지 확인
2. `Fade Out (sec)` 입력 후 `Enter`로 확정했는지 확인
3. `Fade` 모드는 재생 중 동일 키를 다시 눌러야 페이드아웃 트리거

### 16.3 빌드 중 exe 잠금 오류

- 실행 중인 `Pulseboard.exe`를 종료한 뒤 빌드 재시도

## 17. 배포 담당자용 요약

설치 파일 생성:

```powershell
.\build-installer.ps1 -Version 0.1.0
```

산출물:

`dist\installer\Pulseboard-Setup-0.1.0.exe`

## 18. 현재 버전 제한사항

- 고급 DSP(EQ/왜곡/링모드/컨볼루션 리버브/마스터 컴프/리미터)는 UI/모델 중심의 MVP 단계
- MIDI CC Rule의 고급 매핑 동작은 후속 확장 예정
- 시스템 전역 백그라운드 키 훅은 후속 구현 예정
