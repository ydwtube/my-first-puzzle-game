# Two Cursors Word Flip (Unity 2D Prototype)

Unity 2022 LTS 기준 테스트 모드 프로토타입입니다.

## 실행 방법
1. Unity Hub에서 이 저장소 폴더를 프로젝트로 추가합니다.
2. Unity 2022.3 LTS 이상 에디터로 엽니다.
3. `Assets/Scenes/PrototypeScene.unity`를 엽니다.
4. Play를 누르면 테스트 모드가 실행됩니다.

## 조작법
- **마우스 클릭**: 타일 선택(리액션 윈도우 성공 판정)
- **Enter**: 정답 입력 패널 열기
- **정답 제출 버튼 / 입력창 Enter**: 단어 제출
- **R**: 새 라운드 시작

## 구현 내용
- 보드가 `GRID_W x GRID_H` 크기로 생성됩니다.
- 모든 타일은 앞면(철자 표시)으로 시작합니다.
- 정답 단어는 `WORD_BANK`에서 랜덤 선택됩니다.
- 정답 단어에 포함된 문자들이 보드에 최소 1개 이상 포함되도록 생성됩니다.
- AI는 **정답 단어에 포함된 문자 타일만** 뒤집습니다.
- AI가 뒤집은 직후 `REACTION_WINDOW(기본 0.3초)` 내 플레이어가 해당 타일 클릭 시 되돌리기 성공.
- 실패 시 타일은 뒷면 유지.
- 플레이어 커서/AI 커서가 화면에 동시에 표시됩니다(스프라이트형 UI 커서).

## 튜닝 포인트 (Inspector)
`PrototypeGameManager`에서 아래 항목을 조정할 수 있습니다.
- `gridW`, `gridH`
- `reactionWindow`
- `aiCursorSpeed`
- `aiThinkTimeMin`, `aiThinkTimeMax`
- `wordBank`

## Play 모드 체크리스트
- [ ] 라운드 시작 시 타일 전체가 앞면으로 보인다.
- [ ] AI 커서가 타일로 이동한 뒤 flip한다.
- [ ] flip 후 0.3초 내 reaction target 클릭 시 성공 로그가 뜨고 앞면으로 복구된다.
- [ ] 0.3초를 넘기면 실패 로그와 함께 뒷면 유지된다.
- [ ] Enter로 입력창 오픈, 입력창 Enter 또는 버튼으로 정답 제출 가능.
- [ ] 정답 시 승리 로그, 오답 시 정답 공개 로그.
- [ ] R 키로 새 라운드가 정상 시작된다.

## Unity Hub 프로젝트 인식 관련
- Unity Hub에서 정상 인식되도록 `Packages/manifest.json`과 핵심 `ProjectSettings/*.asset` 파일을 추가했습니다.
- 따라서 이 저장소를 바로 **Open/Add project from disk**로 등록해 실행할 수 있습니다.
