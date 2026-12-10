namespace Sudoku.Services
{
    /// <summary>광고 단위 ID. 개발/에디터 빌드는 Google 공식 테스트 ID, 릴리스 빌드는 실제 ID 사용.
    /// 실광고 ID로 개발하면 계정 정지 위험 → 출시 직전에 REPLACE_* 값을 교체할 것.</summary>
    public static class AdIds
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public const string Rewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string Interstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string Banner = "ca-app-pub-3940256099942544/9214589741";
#else
        public const string Rewarded = "ca-app-pub-REPLACE/REWARDED";
        public const string Interstitial = "ca-app-pub-REPLACE/INTERSTITIAL";
        public const string Banner = "ca-app-pub-REPLACE/BANNER";
#endif
    }
}
