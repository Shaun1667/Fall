using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 위에 선 토끼를 함께 움직이게 하는 발판 (움직이는 · 도는 · 시소 · 컨베이어).
    /// 토끼(PlayerController)는 서 있는 콜라이더에서 이것을 찾아, 그 점의 속도를 자기 이동에 더한다.
    /// </summary>
    public interface ISurfaceMotion
    {
        /// <summary>월드 점 point에서 발판 표면이 움직이는 속도 (m/s)</summary>
        Vector3 GetSurfaceVelocity(Vector3 point);
    }

    /// <summary>토끼가 위에 서 있을 때 알림을 받는 발판 (시소 · 무너지는 발판).</summary>
    public interface IStandable
    {
        /// <summary>이번 물리 스텝에 토끼가 위에 서 있다 (worldPoint = 발 접촉점)</summary>
        void OnStood(Vector3 worldPoint);
    }
}
