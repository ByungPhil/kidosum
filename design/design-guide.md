# 기도동행 디자인 가이드 (0단계)

파일: `app.css`(앱에 그대로 복사), `mockup.html`(화면 시안 11개, 상단에 아이콘 스프라이트).

## 적용 방법
- `app.css`를 `wwwroot`에 두고 MAUI와 웹 호스트가 같은 파일을 참조한다. Bootstrap 등 템플릿 CSS는 제거한다(`.btn` 등 이름 충돌).
- `mockup.html` 상단의 `<svg style="display:none">` 스프라이트를 `MainLayout.razor`에 한 번 넣고 `<svg class="icon" aria-hidden="true"><use href="#i-check"/></svg>`로 쓴다. `<base href>` 때문에 `#` 참조가 깨지면 아이콘 컴포넌트로 path를 옮긴다.
- viewport에 `viewport-fit=cover`를 넣는다(안전 영역).
- 시안의 `<style>`(`.gallery`, `.phone`)은 복사하지 않는다.
- 시안의 버튼·링크는 모양만 보여 주며 동작하지 않는다. 날짜·인원·횟수는 예시값이다.

## 화면 골격
```
div.app
 ├ header.app-header   (뒤로 / h1 / 동작 버튼)
 ├ main.app-body       (스크롤. 간격은 .stack 12px, .stack-l 24px)
 ├ button.fab          (내 기도 목록만, main에 .has-fab)
 └ nav.tabbar > a.tab  (NavLink의 .active 사용)
```
기도 모드는 `div.app > main.focus`(탭·헤더 없음). 시트는 `.app > .overlay > .sheet`.

## 화면별 구조

| 화면 | 구성 | 주요 클래스 |
|---|---|---|
| 오늘 | 말씀·시작 버튼, 내 기도(체크 목록), 오늘의 중보(샘플 표시) | `card-hero`, `list`, `check`, `badge-sample` |
| 내 기도 | 검색, 상태 탭, 분류 칩, 카드, 새 기도 | `input`, `segment`, `chips-scroll`, `card`, `fab` |
| 작성/수정 | 제목(필수), 내용, 분류, 대상자, 공개 범위(비활성), 저장 | `field`, `label`, `help`, `chip`, `select` |
| 상세 | 상태·제목, 5단계 요약, 동작 2개, 기록, 기도 버튼 | `journey`, `timeline`, `tl-item` |
| 응답·감사 | 유형 칩, 내용, 저장 | `overlay`, `sheet` |
| 기도 모드 | 시간 칩, 원형 타이머, 현재 제목, 일시정지·다음·마치기 | `focus`, `timer` |
| 알림 | 웹 안내, 알림 카드(스위치·시각·요일) | `notice-warn`, `switch`, `input-time`, `days` |
| 함께 / 선교지 | **샘플 배지 + 안내 상자 필수**, 카드 | `badge-sample`, `notice`, `card-urgent` |
| 나 | 통계, 기록 달력, 설정 목록 | `stats`, `calendar`, `list` |
| 빈 상태·오류 | 안내+버튼, 입력 오류, 삭제 확인, 토스트 | `empty`, `invalid`, `error`, `toast` |

## 상태 표현 규칙
- 색만 쓰지 않는다: 배지는 아이콘+글자, 선택 칩·요일은 ✓, 꺼진 요일은 –, 스위치는 "켜짐/꺼짐" 글자, 활성 탭은 채운 알약 모양+굵기, 여정은 완료/지금/예정 글자와 실선·점선.
- 상태 속성: 칩·요일·체크·토글 버튼은 `aria-pressed`, 상태 탭 `aria-selected`, 스위치 `aria-checked`. CSS가 이 속성으로 모양을 바꾼다(Blazor는 `"true"/"false"` 문자열로 출력).
- 여정: `li.done`, `li.current`(+`aria-current="step"`), 무클래스=예정. 기록: `tl-item request|news|answered|thanks|upcoming`, 무클래스=함께 기도.
- 배지: `badge-praying|answered|thanks|archived|urgent|mission|scope|sample`.
- 버튼: `btn` + `btn-primary|success|danger|ghost`, `btn-block`, `btn-l`, `btn-icon`(aria-label 필수). 비활성은 `disabled`(점선 테두리, 흐리게 하지 않음).
- 타이머: `stroke-dasharray="339.3"`, `stroke-dashoffset = 339.3 × (1 − 남은초/전체초)`.
- 터치: 조작 요소 48px 이상(`--touch`). 달력 날짜는 표시 전용이며, 누르게 만들면 48px로 키운다.

## 색 대비표 (WCAG 2.1 상대 휘도 공식으로 계산)
글자 기준 4.5:1(AA), 윤곽·아이콘 3:1.

| 용도 | 글자 | 배경 | 대비 |
|---|---|---|---|
| 본문 / 배경 | #F4F6FF | #0F1220 | 17.27 |
| 본문 / 카드 | #F4F6FF | #1B2033 | 14.97 |
| 본문 / 버튼면 | #F4F6FF | #242B45 | 12.93 |
| 본문 / 선택 탭 | #F4F6FF | #2E3658 | 10.91 |
| 본문 / 말씀 카드(불리한 지점) | #F4F6FF | #2E2859 | 12.45 |
| 보조 / 배경 | #C3CAE0 | #0F1220 | 11.39 |
| 보조 / 카드 | #C3CAE0 | #1B2033 | 9.87 |
| 보조 / 버튼면 | #C3CAE0 | #242B45 | 8.53 |
| 보조 / 기도 모드 | #C3CAE0 | #29234F | 8.87 |
| 비활성 탭 / 탭바 | #C3CAE0 | #151929 | 10.68 |
| placeholder / 입력창 | #B3BCD8 | #1B2033 | 8.53 |
| placeholder / 시트 입력창 | #B3BCD8 | #0F1220 | 9.84 |
| 비활성 버튼·입력 | #BDC4DC | #2A3150 | 7.31 |
| 주 버튼 글자(노랑~주황) | #171200 | #FFC857~#FFAB5E | 12.16~10.01 |
| 활성 탭 글자 | #FFC857 | #151929 | 11.35 |
| 기도중 배지 | #FFC857 | #3A3022 | 8.40 |
| 응답 배지·버튼 | #5FE0B0 | #16352F | 8.06 |
| 감사 배지 | #FF9ECF | #3A2238 | 7.53 |
| 긴급·삭제 | #FF8A8A | #3D2230 | 6.30 |
| 오류 글자 / 카드 | #FF8A8A | #1B2033 | 7.11 |
| 선교·샘플 배지 | #7DD3FC | #15324A | 7.94 |
| 공개 범위 배지 | #C4B5FD | #2C2752 | 7.49 |
| 샘플 안내문 | #F4F6FF | #15324A | 12.27 |
| 입력·버튼 윤곽(3:1) | #7C87B8 | #1B2033 / #242B45 / #2A3150 | 4.62 / 3.99 / 3.64 |
| 타이머 진행선 / 트랙(3:1) | #FFC857 | #2E3658 | 7.65 |

`--border`(#3A4266)는 장식용이다. 조작 요소 윤곽에는 `--border-strong`을 쓴다.

## 아이콘 (`i-` 접두어, 24×24 선 아이콘)
탭: today, journal, together, globe, me
동작: plus, check, back, next, close, edit, trash, play, pause, search, send
의미: bell, flame(기도중), heart(함께 기도·감사), news(중간 소식), archive, lock(비공개), info, alert(긴급·오류), calendar

## 문구 원칙
죄책감을 주는 표현, 순위, 연속 기록 압박 문구를 쓰지 않는다. 웹에서는 "알림이 울리지 않습니다"를 표시한다.
