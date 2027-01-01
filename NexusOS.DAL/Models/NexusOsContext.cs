using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace NexusOS.DAL.Models;

public partial class NexusOsContext : DbContext
{
    public NexusOsContext()
    {
    }

    public NexusOsContext(DbContextOptions<NexusOsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Candidate> Candidates { get; set; }

    public virtual DbSet<CatContractType> CatContractTypes { get; set; }

    public virtual DbSet<CatCountry> CatCountries { get; set; }

    public virtual DbSet<CatDepartment> CatDepartments { get; set; }

    public virtual DbSet<CatJobTitle> CatJobTitles { get; set; }

    public virtual DbSet<CatLeaveType> CatLeaveTypes { get; set; }

    public virtual DbSet<CatOvertimeType> CatOvertimeTypes { get; set; }

    public virtual DbSet<CatProvince> CatProvinces { get; set; }

    public virtual DbSet<CatWard> CatWards { get; set; }

    public virtual DbSet<Contract> Contracts { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<Leave> Leaves { get; set; }

    public virtual DbSet<MailHistory> MailHistories { get; set; }

    public virtual DbSet<MailTemplate> MailTemplates { get; set; }

    public virtual DbSet<NotificationHistory> NotificationHistories { get; set; }

    public virtual DbSet<NotificationTemplate> NotificationTemplates { get; set; }

    public virtual DbSet<Overtime> Overtimes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<RolePermission> RolePermissions { get; set; }

    public virtual DbSet<SystemSetting> SystemSettings { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<VwRandomBinary> VwRandomBinaries { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer("Name=ConnectionStrings:Context");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Department).WithMany(p => p.Candidates).HasConstraintName("FK_Candidates_Cat_Department");

            entity.HasOne(d => d.JobTitle).WithMany(p => p.Candidates).HasConstraintName("FK_Candidates_Cat_JobTitle");
        });

        modelBuilder.Entity<CatContractType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_Cat_ ContractTypes");

            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<CatCountry>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<CatDepartment>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Manager).WithMany(p => p.CatDepartments).HasConstraintName("FK_Cat_Department_Employees");
        });

        modelBuilder.Entity<CatJobTitle>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<CatLeaveType>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<CatOvertimeType>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<CatProvince>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Country).WithMany(p => p.CatProvinces).HasConstraintName("FK_Cat_Provinces_Cat_Countries");
        });

        modelBuilder.Entity<CatWard>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Province).WithMany(p => p.CatWards).HasConstraintName("FK_Cat_Wards_Cat_Provinces");
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.ContractType).WithMany(p => p.Contracts).HasConstraintName("FK_Contracts_Cat_ContractTypes");

            entity.HasOne(d => d.Employee).WithMany(p => p.Contracts).HasConstraintName("FK_Contracts_Employees");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Country).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Cat_Countries");

            entity.HasOne(d => d.Department).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Cat_Department");

            entity.HasOne(d => d.JobTitle).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Cat_JobTitle");

            entity.HasOne(d => d.Province).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Cat_Provinces");

            entity.HasOne(d => d.Ward).WithMany(p => p.Employees).HasConstraintName("FK_Employees_Cat_Wards");
        });

        modelBuilder.Entity<Leave>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Employee).WithMany(p => p.Leaves).HasConstraintName("FK_Leaves_Employees");

            entity.HasOne(d => d.LeaveType).WithMany(p => p.Leaves).HasConstraintName("FK_Leaves_Cat_LeaveTypes");
        });

        modelBuilder.Entity<MailHistory>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.MailTemplate).WithMany(p => p.MailHistories).HasConstraintName("FK_MailHistories_MailTemplates");
        });

        modelBuilder.Entity<MailTemplate>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<NotificationHistory>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.NotificationTemplate).WithMany(p => p.NotificationHistories).HasConstraintName("FK_NotificationHistories_NotificationTemplates");

            entity.HasOne(d => d.Receiver).WithMany(p => p.NotificationHistories).HasConstraintName("FK_NotificationHistories_Users");
        });

        modelBuilder.Entity<NotificationTemplate>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<Overtime>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Employee).WithMany(p => p.Overtimes).HasConstraintName("FK_Overtimes_Employees");

            entity.HasOne(d => d.OvertimeType).WithMany(p => p.Overtimes).HasConstraintName("FK_Overtimes_Cat_OvertimeTypes");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Role).WithMany(p => p.RolePermissions).HasConstraintName("FK_RolePermissions_Roles");
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Employee).WithMany(p => p.Users).HasConstraintName("FK_Users_Employees");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles).HasConstraintName("FK_UserRoles_Roles");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles).HasConstraintName("FK_UserRoles_Users");
        });

        modelBuilder.Entity<VwRandomBinary>(entity =>
        {
            entity.ToView("vw_RandomBinary");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
