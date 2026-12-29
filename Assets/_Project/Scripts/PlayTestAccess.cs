#if UNITY_EDITOR
// 마우스 좌표를 직접 주입해 편집 입력부터 실제 씬의 콜라이더까지 검증한다.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("WhoPutThatThere.PlayTests")]
// 에디터에서만 편집기 내부의 층별 선택과 인덱스를 직접 검증한다.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("WhoPutThatThere.EditorTests")]
#endif
