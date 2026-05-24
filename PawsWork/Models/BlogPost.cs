using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class BlogPost
{
    public int PostId { get; set; }

    public string Title { get; set; } = null!;

    public string? Summary { get; set; }

    public string? Category { get; set; }

    public DateOnly PublishedAt { get; set; }

    public bool IsPublished { get; set; }

    public string? Content { get; set; }

    public string? CoverEmoji { get; set; }

    public string? AuthorName { get; set; }

    public int ViewCount { get; set; }
}
