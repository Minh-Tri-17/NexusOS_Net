using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace NexusOS.DAL.Models;

public partial class Overtime
{
    [Key]
    public Guid Id { get; set; }

    public Guid? EmployeeId { get; set; }

    public Guid? OvertimeTypeId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? OvertimeRequestCode { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? OvertimeDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? StartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? EndTime { get; set; }

    public int? BreakMinutes { get; set; }

    public int? TotalMinutes { get; set; }

    [Column("OTRate", TypeName = "decimal(5, 2)")]
    public decimal? Otrate { get; set; }

    public bool? IsNightShift { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? CompensationMode { get; set; }

    [StringLength(250)]
    public string? ProjectName { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? FileAttach { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? ApprovalStatus { get; set; }

    public bool? IsDelete { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    [ForeignKey("EmployeeId")]
    [InverseProperty("Overtimes")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("OvertimeTypeId")]
    [InverseProperty("Overtimes")]
    public virtual CatOvertimeType? OvertimeType { get; set; }
}
