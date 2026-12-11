namespace Domain.Entities;

/// <summary>The single role a user holds inside their organization (docs/domain.md, docs/security.md).</summary>
public enum UserRole
{
    /// <summary>sahip</summary>
    Owner = 1,

    /// <summary>satış</summary>
    Sales = 2,

    /// <summary>finans</summary>
    Finance = 3,

    /// <summary>görüntüleyici — read only (D13)</summary>
    Viewer = 4,
}
