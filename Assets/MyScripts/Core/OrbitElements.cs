using System;

/// <summary>
/// 行星識別用的簡單列舉。
/// 目前你只需要 Earth / Venus，其他先放著以後要用可以直接開。
/// </summary>
public enum PlanetId
{
    Mercury,
    Venus,
    Earth,
    Mars,
    Jupiter,
    Saturn,
    Uranus,
    Neptune,
    Pluto
}

public enum OrbitViewMode
{
    Heliocentric,     // 以太陽為中心：兩顆星都繞同一個日心原點
    Planet1Centered,  // 以行星1為中心：行星1在 origin，行星2做相對運動
    Planet2Centered   // 以行星2為中心：行星2在 origin，行星1做相對運動
}

/// <summary>
/// Kepler 軌道六要素 + 時間相關參數。
/// 單位說明：
/// - a: 半長軸（天文單位 AU）
/// - e: 偏心率
/// - iDeg: 軌道傾角（度）
/// - omegaDeg: 近心點幅角 Argument of Perihelion（度）
/// - OmegaDeg: 升交點經度 Longitude of Ascending Node（度）
/// - M0Deg: epoch 時刻的平均近點角（度）
/// - epochJulianDate: 參考 Julian Date（通常 J2000 = 2451545.0）
/// - nDegPerDay: 平均運動（度 / 天）
/// </summary>
[Serializable]
public struct OrbitElements
{
    public double a;                // Semi-major axis (AU)
    public double e;                // Eccentricity
    public double iDeg;             // Inclination (deg)
    public double OmegaDeg;         // Longitude of ascending node (deg)
    public double omegaDeg;         // Argument of perihelion (deg)
    public double M0Deg;            // Mean anomaly at epoch (deg)
    public double epochJulianDate;  // Reference epoch (JD)
    public double nDegPerDay;       // Mean motion (deg/day)

    public OrbitElements(
        double a,
        double e,
        double iDeg,
        double OmegaDeg,
        double omegaDeg,
        double M0Deg,
        double epochJulianDate,
        double nDegPerDay)
    {
        this.a = a;
        this.e = e;
        this.iDeg = iDeg;
        this.OmegaDeg = OmegaDeg;
        this.omegaDeg = omegaDeg;
        this.M0Deg = M0Deg;
        this.epochJulianDate = epochJulianDate;
        this.nDegPerDay = nDegPerDay;
    }
}

/// <summary>
/// 預設的行星軌道元素（J2000.0）
/// 數值直接對應你 Python 代碼中的 ORBITAL_ELEMENTS。
/// 之後 KeplerOrbitSolver 會從這裡拿資料。
/// </summary>
public static class OrbitElementLibrary
{
    /// <summary>
    /// J2000.0 epoch 對應的 Julian Date。
    /// </summary>
    public const double J2000 = 2451545.0;

    public static readonly OrbitElements Mercury = new OrbitElements(
        a: 0.38709927,
        e: 0.20563593,
        iDeg: 7.00497902,
        OmegaDeg: 48.33076593,
        omegaDeg: 77.45779628,
        M0Deg: 252.25032350,
        epochJulianDate: J2000,
        nDegPerDay: 4.0923344368
    );

    public static readonly OrbitElements Venus = new OrbitElements(
        a: 0.72333566,
        e: 0.00677672,
        iDeg: 3.39467605,
        OmegaDeg: 76.67984255,
        omegaDeg: 131.60246718,
        M0Deg: 181.97909950,
        epochJulianDate: J2000,
        nDegPerDay: 1.6021302244
    );

    public static readonly OrbitElements Earth = new OrbitElements(
        a: 1.00000261,
        e: 0.01671123,
        iDeg: -0.00001531,
        OmegaDeg: 0.0,
        omegaDeg: 102.93768193,
        M0Deg: 100.46457166,
        epochJulianDate: J2000,
        nDegPerDay: 0.9856002585
    );

    public static readonly OrbitElements Mars = new OrbitElements(
        a: 1.52371034,
        e: 0.09339410,
        iDeg: 1.84969142,
        OmegaDeg: 49.55953891,
        omegaDeg: -23.94362959,
        M0Deg: -4.55343205,
        epochJulianDate: J2000,
        nDegPerDay: 0.5240207766
    );

    public static readonly OrbitElements Jupiter = new OrbitElements(
        a: 5.20288700,
        e: 0.04838624,
        iDeg: 1.30439695,
        OmegaDeg: 100.47390909,
        omegaDeg: 14.72847983,
        M0Deg: 34.39644051,
        epochJulianDate: J2000,
        nDegPerDay: 0.0830853001
    );

    public static readonly OrbitElements Saturn = new OrbitElements(
        a: 9.53667594,
        e: 0.05386179,
        iDeg: 2.48599187,
        OmegaDeg: 113.66242448,
        omegaDeg: 92.59887831,
        M0Deg: 49.95424423,
        epochJulianDate: J2000,
        nDegPerDay: 0.0334442282
    );

    public static readonly OrbitElements Uranus = new OrbitElements(
        a: 19.18916464,
        e: 0.04725744,
        iDeg: 0.77263783,
        OmegaDeg: 74.01692503,
        omegaDeg: 170.95427630,
        M0Deg: 313.23810451,
        epochJulianDate: J2000,
        nDegPerDay: 0.0117459038
    );

    public static readonly OrbitElements Neptune = new OrbitElements(
        a: 30.06992276,
        e: 0.00859048,
        iDeg: 1.77004347,
        OmegaDeg: 131.78422574,
        omegaDeg: 44.96476227,
        M0Deg: -55.12002969,
        epochJulianDate: J2000,
        nDegPerDay: 0.0059810934
    );

    public static readonly OrbitElements Pluto = new OrbitElements(
        a: 39.48211675,
        e: 0.24882730,
        iDeg: 17.14001206,
        OmegaDeg: 110.30393684,
        omegaDeg: 224.06891629,
        M0Deg: 238.92903833,
        epochJulianDate: J2000,
        nDegPerDay: 0.0039674474
    );

    /// <summary>
    /// 方便之後用 enum 來拿對應的軌道參數。
    /// 你現在可以只用 Earth / Venus，其他之後再用也 OK。
    /// </summary>
    public static OrbitElements GetElements(PlanetId planet)
    {
        switch (planet)
        {
            case PlanetId.Mercury: return Mercury;
            case PlanetId.Venus:   return Venus;
            case PlanetId.Earth:   return Earth;
            case PlanetId.Mars:    return Mars;
            case PlanetId.Jupiter: return Jupiter;
            case PlanetId.Saturn:  return Saturn;
            case PlanetId.Uranus:  return Uranus;
            case PlanetId.Neptune: return Neptune;
            case PlanetId.Pluto:   return Pluto;
            default:               return Earth;
        }
    }
}
