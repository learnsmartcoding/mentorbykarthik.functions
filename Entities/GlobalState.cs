using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MentorByKarthik.Functions.Entities;

[PrimaryKey("UserFunctionId", "UserTableId")]
[Table("GlobalState", Schema = "az_func")]
public partial class GlobalState
{
    [Key]
    [Column("UserFunctionID")]
    [StringLength(16)]
    [Unicode(false)]
    public string UserFunctionId { get; set; } = null!;

    [Key]
    [Column("UserTableID")]
    public int UserTableId { get; set; }

    public long LastSyncVersion { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime LastAccessTime { get; set; }
}
