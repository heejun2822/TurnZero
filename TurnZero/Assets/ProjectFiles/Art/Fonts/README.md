# Pretendard TMP 폰트

2026-12-10. 원본은 `Assets/External/Fonts/Pretendard`의 Pretendard 1.3.9 정적 OTF다. 원본 출처와 SIL Open Font License는 해당 폴더에 보관한다.

| 에셋 | 권장 용도 |
|---|---|
| Pretendard-Regular SDF.asset | 설명·도움말 |
| Pretendard-Medium SDF.asset | 버튼·HUD |
| Pretendard-Bold SDF.asset | 제목·턴·중요 수치 |

각 에셋에는 TMP 폰트, Distance Field 머티리얼, 아틀라스 텍스처가 함께 저장된다. TMP_Text의 Font Asset에 원하는 굵기의 에셋을 연결한다. Regular의 500/700 가중치는 각각 Medium/Bold로, Medium의 700 가중치는 Bold로 연결되어 있다.

## 생성 설정

| 항목 | 값 |
|---|---|
| Atlas Population Mode | Dynamic |
| Atlas Render Mode | SDFAA |
| Sampling Point Size / Padding | 64 / 8 |
| Atlas Width / Height | 1024 / 1024 |
| Multi Atlas Textures | 사용 |
| Clear Dynamic Data On Build | 사용 |

처음에는 글리프가 없는 작은 텍스처로 저장하며 실제 텍스트가 사용하는 문자를 실행 중 추가한다. 한 아틀라스가 차면 새 페이지를 만든다. 편집 중 쌓인 캐시를 빌드에 고정하지 않도록 빌드 시 동적 데이터를 비운다. Inspector의 Clear Dynamic Data로 편집 중 캐시를 직접 비울 수도 있다.

Dynamic에는 원본 OTF가 필요하며 게임 배포 시 원본 저작권 고지·라이선스도 포함한다. Dynamic OS로 바꾸지 않는다. 아틀라스 페이지가 늘수록 메모리와 머티리얼별 렌더링 부담이 증가한다. 1024×1024 Alpha8 한 장의 픽셀 데이터는 약 1 MiB이며 CPU 사본과 플랫폼별 오버헤드는 별도다. 다국어 문구가 계속 바뀌는 개발 단계에는 Dynamic을 사용하고, 출시 전에 실제 번역 문자 집합·최초 표시 비용·메모리를 측정해 사전 채움이나 Static 구성을 검토한다.

## 검증

3종 모두 임시 프리뷰 씬에서 한글·영문·숫자를 포함한 61자 문장으로 TMP 메시가 생성되는 것을 확인했다. 한글 512자 추가 검사에서 누락 없이 총 554자를 등록했고 아틀라스는 Regular 3장, Medium 3장, Bold 4장으로 자동 확장됐다. 검사는 임시 폰트를 사용해 저장된 에셋은 글리프 0개인 초기 상태를 유지한다. 각 에셋의 원본 참조·머티리얼·텍스처와 가중치 연결도 저장한다.

로비·인게임·월드 UI와 런타임 피해 숫자에 역할별 폰트를 연결했다. 상세한 언어 선택·문자열 테이블·CSV 편집 절차는 [Localization 안내](../../../../../Project/Localization.md)에 둔다. 모바일 실기기의 표시 시간·메모리는 이후 측정 대상이다.
