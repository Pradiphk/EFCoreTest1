using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection.Metadata;
using System.Threading.Tasks;
using EFCoreTest.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace EFCoreTest.Services;

public class CodingTestService(AppDbContext db, ILogger<CodingTestService> logger) : ICodingTestService
{
    private readonly AppDbContext _db = db;
    private readonly ILogger<CodingTestService> _logger = logger;
    private readonly int recordsPerPage = 1000;
    public async Task GeneratePostSummaryReportAsync(int maxItems)
    {
        // Task placeholder:
        // - Emit REPORT_START, then up to `maxItems` lines prefixed with "POST_SUMMARY|" and
        //   finally REPORT_END. Each summary line must include PostId|AuthorName|CommentCount|LatestCommentAuthor.
        // - Method must be read-only and efficient for large datasets;
        // Implement the method body in the assessment; do not change the signature.

        if (maxItems == 0) return;

        int totalPageNumber = 0;

        if (maxItems > recordsPerPage)
            totalPageNumber = maxItems / recordsPerPage;

        var postSummaryQuery = _db.Posts.Include(p => p.Author).Include(p => p.Comments).OrderByDescending(p => p.CreatedAt).
                Select(p => new
                {
                    PostID = p.Id,
                    AuthorName = p.Author != null ? p.Author.Name : "",
                    CommentCount = p.Comments.Count,
                    LatestCommentAuthor = p.Comments
                             .OrderByDescending(c => c.CreatedAt).Select(p => p.Author != null ? p.Author.Name : "").FirstOrDefault()

                }).AsQueryable();

        for (var pageNo = 0; pageNo <= totalPageNumber; pageNo++)
        {
            var result = await postSummaryQuery.Skip(pageNo * recordsPerPage).Take(recordsPerPage).ToListAsync();

            foreach (var post in result)
            {
                var postSummary = string.Join('|', "POST_SUMMARY", post.PostID.ToString(), post.AuthorName, post.CommentCount.ToString(), post.LatestCommentAuthor);

                _logger.LogInformation(postSummary);
            }
        }

        _logger.LogInformation("REPORT_END");


        //throw new NotImplementedException("Implement GeneratePostSummaryReportAsync according to assessment requirements.");
    }

    public async Task<IList<PostDto>> SearchPostSummariesAsync(string query, int maxResults = 50)
    {
        // Task placeholder:
        // - Return at most `maxResults` PostDto entries.
        // - Treat null/empty/whitespace query as no filter (return unfiltered results up to maxResults).
        // - Matching: case-insensitive substring in Title OR Content.
        // - Order by CreatedAt descending, project to PostDto, and avoid materializing full entities.
        // Implement the method body in the assessment; do not change the signature.

        if (maxResults == 0) return [];

        var searchQuery = _db.Posts.Include(p => p.Author).Include(p => p.Comments).AsQueryable();

        if (!query.IsNullOrEmpty())
            searchQuery = searchQuery.Where(
                    p => query.IsNullOrEmpty() || p.Title.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                    || p.Content.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                    ).AsQueryable();


        var finalQuery = searchQuery.OrderByDescending(p => p.CreatedAt).
            Select(p => new PostDto
            {
                Id = p.Id,
                Title = p.Title,
                Excerpt = p.Content,
                AuthorName = p.Author != null ? p.Author.Name : "",
                CommentCount = p.Comments.Count,
                CreatedAt = p.CreatedAt
            }).Take(maxResults);

        return await finalQuery.ToListAsync();

        //throw new NotImplementedException("Implement SearchPostSummariesAsync according to assessment requirements.");
    }

    public async Task<IList<PostDto>> SearchPostSummariesAsync<TKey>(string query, int skip, int take, Expression<Func<PostDto, TKey>> orderBySelector, bool descending)
    {
        // Task placeholder:
        // - Server-side filter by `query` (null/empty => no filter), server-side ordering based on
        //   the provided DTO selector, then Skip/Take for paging. Project to PostDto and avoid
        //   per-row queries or client-side paging.
        // - Implementations may choose which selectors to support; unsupported selectors may
        //   be rejected by the grader.
        // Implement the method body in the assessment; do not change the signature.

        if (take == 0) return [];

        var searchQuery = _db.Posts.Include(p => p.Author).Include(p => p.Comments).AsQueryable();

        if (!query.IsNullOrEmpty())
            searchQuery = searchQuery.Where(
                    p => query.IsNullOrEmpty() || p.Title.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                    || p.Content.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                    ).AsQueryable();

        var finalQuery = searchQuery.Select(p => new PostDto
        {
            Id = p.Id,
            Title = p.Title,
            AuthorName = p.Author != null ? p.Author.Name : "",
            CommentCount = p.Comments.Count,
            CreatedAt = p.CreatedAt,
            Excerpt = p.Content
        });

        if (descending)
            finalQuery = finalQuery.OrderByDescending(orderBySelector);
        else
            finalQuery = finalQuery.OrderBy(orderBySelector);

        finalQuery = finalQuery.Skip(skip).Take(take);

        return await finalQuery.ToListAsync();

        //throw new NotImplementedException("Implement SearchPostSummariesAsync (paged) according to assessment requirements.");
    }
}
