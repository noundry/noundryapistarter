using Noundry.Tuxedo.Contrib;
using Noundry.Tuxedo.Bowtie.Attributes;

namespace NoundryAPIStarter.Core.Models;

[Table("users")]
[TableOrder(1)]
public class User
{
    [ExplicitKey]
    [Column("id")]
    [DefaultValue("gen_random_uuid()", IsRawSql = true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("email", MaxLength = 255)]
    [Index("ix_users_email", IsUnique = true)]
    public string Email { get; set; } = string.Empty;

    [Column("password_hash", MaxLength = 255)]
    public string? PasswordHash { get; set; }

    [Column("first_name", MaxLength = 100)]
    public string FirstName { get; set; } = string.Empty;

    [Column("last_name", MaxLength = 100)]
    public string LastName { get; set; } = string.Empty;

    [Column("role", MaxLength = 50)]
    [DefaultValue("User")]
    public string Role { get; set; } = "User";

    [Column("is_active")]
    [DefaultValue("true", IsRawSql = true)]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    [DefaultValue("NOW()", IsRawSql = true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [Computed]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
