using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace NexusOS.DAL.Models;

[Table("Cat_OvertimeTypes")]
public partial class CatOvertimeType
{
    [Key]
    public Guid Id { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? OvertimeTypeCode { get; set; }

    [StringLength(250)]
    public string? OvertimeTypeName { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? DayRate { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? NightRate { get; set; }

    public bool? IsDelete { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    [InverseProperty("OvertimeType")]
    public virtual ICollection<Overtime> Overtimes { get; set; } = new List<Overtime>();
}
