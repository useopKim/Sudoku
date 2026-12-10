using System;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>
    /// 광고 제거 상품(비소모성) 자리표시자. Unity IAP(또는 Google Play Billing) 연동 후 구현을 교체한다.
    /// 구매 성공 시: progress.adsRemoved = true → ads.AdsRemoved = true → SaveProgress().
    /// 구매 복원은 스토어 구매 내역으로 재검증해야 한다(클라우드 병합의 adsRemoved는 신뢰하지 않음).
    /// </summary>
    public sealed class NullIapService : IIapService
    {
        readonly UserProgressData _progress; readonly IAdService _ads;
        public NullIapService(UserProgressData progress, IAdService ads) { _progress = progress; _ads = ads; }

        public bool AdsRemoved => _progress.adsRemoved;
        public void Init() { _ads.AdsRemoved = _progress.adsRemoved; }
        public void BuyRemoveAds(Action<bool> done) { UnityEngine.Debug.LogWarning("[IAP] 미구현: Unity IAP 연동 필요"); done?.Invoke(false); }
        public void Restore(Action<bool> done) { UnityEngine.Debug.LogWarning("[IAP] 미구현"); done?.Invoke(false); }
    }
}
