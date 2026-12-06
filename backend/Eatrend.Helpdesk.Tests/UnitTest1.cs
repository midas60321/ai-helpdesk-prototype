namespace Eatrend.Helpdesk.Tests;

public class PriorityMatrixTests
{
    [Fact]
    public async Task OrganizationWideOutageIsCritical()
    {
        Eatrend.Helpdesk.Api.Services.AI.MockAiAnalyzer analyzer = new();
        Eatrend.Helpdesk.Api.DTOs.AiAssessment assessment = await analyzer.AnalyzeAsync("A teljes vállalat hálózata leállt", "Nincs elérés", CancellationToken.None);
        Assert.Equal(Eatrend.Helpdesk.Api.Models.BusinessImpact.Organization, assessment.BusinessImpact);
        Assert.Equal(Eatrend.Helpdesk.Api.Models.TicketPriority.Critical, assessment.Priority);
    }
}
