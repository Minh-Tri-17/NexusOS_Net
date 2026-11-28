using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace NexusOS.DAL.Models;

public partial class Candidate
{
    [Key]
    public Guid Id { get; set; }

    public Guid? DepartmentId { get; set; }

    public Guid? JobTitleId { get; set; }

    public Guid? StoreId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? CandidateCode { get; set; }

    [StringLength(250)]
    public string? CandidateName { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? Gender { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? Photo { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Email { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? PhoneNumber { get; set; }

    [StringLength(250)]
    public string? WorkLocation { get; set; }

    public bool? IsBookmarked { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? Stage { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? AppliedDate { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? ExpectedSalary { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? ExperienceYears { get; set; }

    public int? MatchScore { get; set; }

    [StringLength(1000)]
    public string? Skills { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? FileAttach { get; set; }

    public string? InterviewerNote { get; set; }

    public bool? IsDelete { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    [ForeignKey("DepartmentId")]
    [InverseProperty("Candidates")]
    public virtual CatDepartment? Department { get; set; }

    [ForeignKey("JobTitleId")]
    [InverseProperty("Candidates")]
    public virtual CatJobTitle? JobTitle { get; set; }
}
