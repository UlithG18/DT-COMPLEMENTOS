using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PQRSPlatform.Application.DTOs;
using PQRSPlatform.Application.Services;

namespace PQRSPlatform.API.Controllers;

[ApiController]
[Route("api/v1/kb-articles")]
[Authorize]
public class KnowledgeBaseController : ControllerBase
{
    private readonly KnowledgeBaseService _knowledgeBaseService;

    public KnowledgeBaseController(KnowledgeBaseService knowledgeBaseService)
    {
        _knowledgeBaseService = knowledgeBaseService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var articles = await _knowledgeBaseService.GetAllArticlesAsync();
        return Ok(articles);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var article = await _knowledgeBaseService.GetArticleByIdAsync(id);
        if (article is null)
            return NotFound(new { message = "Article not found." });

        return Ok(article);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateKnowledgeArticleRequest request)
    {
        var article = await _knowledgeBaseService.CreateArticleAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = article.Id }, article);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateKnowledgeArticleRequest request)
    {
        var article = await _knowledgeBaseService.UpdateArticleAsync(id, request);
        if (article is null)
            return NotFound(new { message = "Article not found." });

        return Ok(article);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _knowledgeBaseService.DeleteArticleAsync(id);
        return NoContent();
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] SearchKnowledgeRequest request)
    {
        var results = await _knowledgeBaseService.SearchAsync(request);
        return Ok(results);
    }
}
