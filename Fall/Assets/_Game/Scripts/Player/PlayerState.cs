namespace Carrot.Player
{
    /// <summary>
    /// 토끼 상태 (기획서 6장). 우산이 뒤집혔는가(Flipped)는 상태가 아니라 PlayerController.UmbrellaFlipped 표시 —
    /// 뒤집혀도 Falling · Bounced 등으로 움직이고, 착지하면 풀린다.
    /// </summary>
    public enum PlayerState
    {
        /// <summary>땅 위. 걷기 · 점프</summary>
        Grounded,
        /// <summary>우산 접고 떨어지는 중</summary>
        Falling,
        /// <summary>우산 펴고 떨어지는 중 (활강 포함)</summary>
        Floating,
        /// <summary>상승기류를 타고 오르는 중 (우산 편 채)</summary>
        Lifted,
        /// <summary>점프대로 튀어 오르는 중 (올라가는 동안)</summary>
        Bounced
    }
}
