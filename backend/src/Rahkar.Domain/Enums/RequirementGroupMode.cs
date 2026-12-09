namespace Rahkar.Domain.Enums;

/// <summary>نحوه ارزیابی گروه‌های مدرک یا تضمین طرح</summary>
public enum RequirementGroupMode
{
    /// <summary>برای هر گروه حداقل MinCount از همان گروه</summary>
    PerGroupMinCount = 0,

    /// <summary>جمع وزن (Weight) مدارک/تضامین ارائه‌شده ≥ MinTotalWeight</summary>
    TotalWeight = 1
}
