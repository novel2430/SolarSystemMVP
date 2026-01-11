using System;
using UnityEngine;

/// <summary>
/// 使用 Kepler 軌道六要素計算行星在日心座標系下的位置（單位：AU）。
/// 所有比較耗腦的數學都集中在這裡，其他地方只需要呼叫 CalculatePosition。
/// </summary>
public static class KeplerOrbitSolver
{
    const double TwoPi = Math.PI * 2.0;

    /// <summary>
    /// 角度轉弧度。
    /// </summary>
    static double Deg2Rad(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    /// <summary>
    /// 把角度（弧度）正規化到 [0, 2π) 範圍。
    /// </summary>
    static double NormalizeAngleRad(double angle)
    {
        double result = angle % TwoPi;
        if (result < 0.0)
            result += TwoPi;
        return result;
    }

    /// <summary>
    /// 解 Kepler 方程：M = E - e * sin(E)
    /// 使用 Newton-Raphson 迭代。
    /// 
    /// 參數：
    /// - M：平均近點角（弧度）
    /// - e：偏心率
    /// 回傳：
    /// - E：偏近點角（弧度）
    /// </summary>
    public static double SolveKepler(double M, double e, double tolerance = 1e-8, int maxIterations = 30)
    {
        // 初始猜測：偏心率小時用 M，大一點時用 π
        double E = (e < 0.8) ? M : Math.PI;

        for (int i = 0; i < maxIterations; i++)
        {
            double f = E - e * Math.Sin(E) - M;          // f(E) = E - e sin(E) - M
            double fPrime = 1.0 - e * Math.Cos(E);       // f'(E) = 1 - e cos(E)

            double delta = f / fPrime;
            E -= delta;

            if (Math.Abs(delta) < tolerance)
                break;
        }

        return E;
    }

    /// <summary>
    /// 使用 Kepler 軌道六要素計算在指定 Julian Date 下的日心位置。
    /// 回傳 Vector3(x, y, z)，單位：AU。
    /// 
    /// 座標系：日心黃道座標（與你 Python 版本一致）。
    /// </summary>
    public static Vector3 CalculatePosition(OrbitElements elem, double julianDate)
    {
        // 1) 距離 epoch 過了幾天
        double dtDays = julianDate - elem.epochJulianDate;

        // 2) 平均近點角 M(t) = M0 + n * dt
        double M0Rad = Deg2Rad(elem.M0Deg);
        double nRadPerDay = Deg2Rad(elem.nDegPerDay);
        double M = M0Rad + nRadPerDay * dtDays;
        M = NormalizeAngleRad(M);

        // 3) 解 Kepler 方程求偏近點角 E
        double E = SolveKepler(M, elem.e);

        // 4) 真近點角 ν（true anomaly）
        double sqrt1pe = Math.Sqrt(1.0 + elem.e);
        double sqrt1me = Math.Sqrt(1.0 - elem.e);

        double sinEOver2 = Math.Sin(E * 0.5);
        double cosEOver2 = Math.Cos(E * 0.5);

        double nu = 2.0 * Math.Atan2(
            sqrt1pe * sinEOver2,
            sqrt1me * cosEOver2
        );
        nu = NormalizeAngleRad(nu);

        // 5) 與太陽距離 r
        double r = elem.a * (1.0 - elem.e * Math.Cos(E));   // a * (1 - e cosE)

        // 6) 軌道平面座標 (x_orb, y_orb, 0)
        double xOrb = r * Math.Cos(nu);
        double yOrb = r * Math.Sin(nu);
        double zOrb = 0.0;

        // 7) 轉到 3D 日心黃道座標
        // 轉角（全部轉成弧度）
        double iRad = Deg2Rad(elem.iDeg);
        double omegaRad = Deg2Rad(elem.omegaDeg);
        double OmegaRad = Deg2Rad(elem.OmegaDeg);

        // 7.1 繞 z 軸旋轉 ω（近心點幅角）
        double cosOmega = Math.Cos(omegaRad);
        double sinOmega = Math.Sin(omegaRad);

        double x1 = cosOmega * xOrb - sinOmega * yOrb;
        double y1 = sinOmega * xOrb + cosOmega * yOrb;
        double z1 = zOrb;

        // 7.2 繞 x 軸旋轉 i（傾角）
        double cosI = Math.Cos(iRad);
        double sinI = Math.Sin(iRad);

        double x2 = x1;
        double y2 = cosI * y1 - sinI * z1;
        double z2 = sinI * y1 + cosI * z1;

        // 7.3 繞 z 軸旋轉 Ω（升交點經度）
        double cosBigOmega = Math.Cos(OmegaRad);
        double sinBigOmega = Math.Sin(OmegaRad);

        double x = cosBigOmega * x2 - sinBigOmega * y2;
        double y = sinBigOmega * x2 + cosBigOmega * y2;
        double z = z2;

        // 回傳時轉成 float，單位仍是 AU。
        return new Vector3(
            (float)x,
            (float)y,
            (float)z
        );
    }

    /// <summary>
    /// 如果你有「距離 epoch 過了幾天」而不是 Julian Date，
    /// 可以用這個便捷版本：daysSinceEpoch = julianDate - epochJulianDate。
    /// </summary>
    public static Vector3 CalculatePositionFromDaysSinceEpoch(OrbitElements elem, double daysSinceEpoch)
    {
        double jd = elem.epochJulianDate + daysSinceEpoch;
        return CalculatePosition(elem, jd);
    }
}
