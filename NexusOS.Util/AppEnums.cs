namespace NexusOS.Util
{
    public enum FilterOperator
    {
        /// <summary>
        /// So khớp tương đối, thường dùng cho string (SQL: LIKE '%value%')
        /// </summary>
        Like,

        /// <summary>
        /// Bằng nhau (=)
        /// </summary>
        Equal,

        /// <summary>
        /// Khác nhau (!=)
        /// </summary>
        NotEqual,

        /// <summary>
        /// Lớn hơn (>)
        /// </summary>
        GreaterThan,

        /// <summary>
        /// Lớn hơn hoặc bằng (>=)
        /// </summary>
        GreaterOrEqual,

        /// <summary>
        /// Nhỏ hơn (<)
        /// </summary>
        LessThan,

        /// <summary>
        /// Nhỏ hơn hoặc bằng (<=)
        /// </summary>
        LessOrEqual,

        /// <summary>
        /// Trong khoảng từ ... đến ... (áp dụng cho số hoặc ngày)
        /// </summary>
        Between,

        /// <summary>
        /// Chuỗi chứa giá trị con (string.Contains) → SQL: LIKE '%value%'
        /// </summary>
        Contains
    }

    public enum FilterType
    {
        String,
        Number,
        Date,
        Boolean,
        Guid,
    }

    public enum UserStatus
    {
        /// <summary>
        /// Đang hoạt động
        /// </summary>
        Active,

        /// <summary>
        /// Ngừng hoạt động
        /// </summary>
        Inactive,

        /// <summary>
        /// Đã bị khóa
        /// </summary>
        Locked
    }

    public enum HealthStatus
    {
        /// <summary>
        /// Hoạt động bình thường
        /// </summary>
        Healthy,

        /// <summary>
        /// Hoạt động suy giảm / chậm
        /// </summary>
        Degraded,

        /// <summary>
        /// Lỗi / không thể kết nối
        /// </summary>
        Unhealthy,

        /// <summary>
        /// Chưa được cấu hình
        /// </summary>
        NotConfigured
    }

    public enum LeaveCapStatus
    {
        /// <summary>
        /// Xanh - Bình thường (dưới ngưỡng cảnh báo)
        /// </summary>
        Normal,

        /// <summary>
        /// Vàng - Cảnh báo (sắp chạm hoặc chạm ngưỡng ngày nghỉ trong tháng)
        /// </summary>
        Warning,

        /// <summary>
        /// Đỏ - Vượt ngưỡng (nghỉ quá số ngày tối đa trong tháng)
        /// </summary>
        Exceeded
    }

    public enum ApprovalStatus
    {
        /// <summary>
        /// Chờ duyệt
        /// </summary>
        Pending,

        /// <summary>
        /// Đã duyệt
        /// </summary>
        Approved,

        /// <summary>
        /// Từ chối
        /// </summary>
        Rejected,

        /// <summary>
        /// Đã hủy
        /// </summary>
        Cancelled
    }
}
