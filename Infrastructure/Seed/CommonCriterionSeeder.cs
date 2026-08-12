using Application.Common;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Seed
{
    public static class CommonCriterionSeeder
    {
        private const string OrganizationCode = "QLHT";

        public static async Task SeedAsync(
            AppDbContext context,
            ILogger logger,
            CancellationToken cancellationToken = default)
        {
            var organization = await context.Organizations
                .FirstOrDefaultAsync(
                    x => x.Code == OrganizationCode && !x.IsDeleted,
                    cancellationToken);
            if (organization == null)
            {
                logger.LogWarning(
                    "CommonCriterion seed skipped because organization {OrganizationCode} was not found.",
                    OrganizationCode);
                return;
            }

            var existingCriteria = await context.CommonCriteria
                .Where(x => x.OrganizationId == organization.Id)
                .ToListAsync(cancellationToken);
            var criteriaByCode = existingCriteria
                .GroupBy(x => x.Code)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
            var now = VietnamTime.Now;
            var definitions = Definitions();
            var addedCount = 0;

            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                foreach (var definition in definitions.Where(x => x.ParentCode == null))
                {
                    if (criteriaByCode.ContainsKey(definition.Code))
                    {
                        continue;
                    }

                    var criterion = CreateCriterion(organization.Id, definition, null, now);
                    await context.CommonCriteria.AddAsync(criterion, cancellationToken);
                    criteriaByCode[criterion.Code] = criterion;
                    addedCount++;
                }

                await context.SaveChangesAsync(cancellationToken);

                foreach (var definition in definitions.Where(x => x.ParentCode != null))
                {
                    if (criteriaByCode.ContainsKey(definition.Code))
                    {
                        continue;
                    }

                    if (!criteriaByCode.TryGetValue(definition.ParentCode!, out var parent))
                    {
                        logger.LogWarning(
                            "CommonCriterion {Code} skipped because parent {ParentCode} was not found.",
                            definition.Code,
                            definition.ParentCode);
                        continue;
                    }

                    var criterion = CreateCriterion(organization.Id, definition, parent.Id, now);
                    await context.CommonCriteria.AddAsync(criterion, cancellationToken);
                    criteriaByCode[criterion.Code] = criterion;
                    addedCount++;
                }

                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                logger.LogInformation(
                    "CommonCriterion seed completed for organization {OrganizationCode}. Added {AddedCount} records.",
                    OrganizationCode,
                    addedCount);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private static CommonCriterion CreateCriterion(
            Guid organizationId,
            CriterionDefinition definition,
            Guid? parentId,
            DateTime now)
        {
            return new CommonCriterion
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                ParentId = parentId,
                Code = definition.Code,
                Content = definition.Content,
                MaxScore = definition.MaxScore,
                CriterionType = definition.CriterionType,
                SortOrder = definition.SortOrder,
                IsActive = true,
                IsDeleted = false,
                CreatedDate = now
            };
        }

        private static List<CriterionDefinition> Definitions()
        {
            return
            [
                new("1", "Về phẩm chất chính trị, đạo đức, lối sống, thực hiện trách nhiệm nêu gương", 18, CriterionType.GROUP, 1, null),
                new("1.1", "Tuyệt đối trung thành với Đảng, Tổ quốc và Nhân dân; có lập trường, bản lĩnh chính trị vững vàng.", 2, CriterionType.ITEM, 1, "1"),
                new("1.2", "Có tinh thần yêu nước, tận tụy phục vụ Nhân dân; đặt lợi ích tập thể lên trên lợi ích cá nhân.", 2, CriterionType.ITEM, 2, "1"),
                new("1.3", "Chấp hành nghiêm chủ trương, nghị quyết, quy định của Đảng, pháp luật của Nhà nước và quy định của cơ quan.", 2, CriterionType.ITEM, 3, "1"),
                new("1.4", "Có tinh thần tự giác, trách nhiệm cao trong nghiên cứu, học tập và cập nhật kiến thức mới.", 2, CriterionType.ITEM, 4, "1"),
                new("1.5", "Có phẩm chất đạo đức, lối sống trong sáng, trung thực, khiêm tốn, chân thành và thực hiện trách nhiệm nêu gương.", 2, CriterionType.ITEM, 5, "1"),
                new("1.6", "Không tham vọng quyền lực, không tham nhũng, lãng phí, vụ lợi, lợi ích nhóm; đấu tranh chống các biểu hiện tiêu cực.", 2, CriterionType.ITEM, 6, "1"),
                new("1.7", "Có uy tín, tiêu biểu về phẩm chất đạo đức và phong cách công tác; có tinh thần đoàn kết với đồng chí, đồng nghiệp.", 2, CriterionType.ITEM, 7, "1"),
                new("1.8", "Có tinh thần chủ động, đổi mới sáng tạo; phấn đấu vì mục tiêu phát triển của cơ quan, đơn vị.", 2, CriterionType.ITEM, 8, "1"),
                new("1.9", "Thực hiện kê khai, công khai tài sản, thu nhập theo quy định; báo cáo đầy đủ, trung thực khi được yêu cầu.", 2, CriterionType.ITEM, 9, "1"),

                new("2", "Về năng lực lãnh đạo, đổi mới, trách nhiệm và tổ chức thực hiện nhiệm vụ", 4, CriterionType.GROUP, 2, null),
                new("2.1", "Có tư duy đổi mới, phương pháp làm việc khoa học, chủ động trong lãnh đạo, chỉ đạo và tổ chức thực hiện nhiệm vụ.", 1, CriterionType.ITEM, 1, "2"),
                new("2.2", "Luôn bám sát thực tiễn, có cách làm sáng tạo, đạt hiệu quả cao trong lãnh đạo, chỉ đạo và tổ chức thực hiện nhiệm vụ.", 1, CriterionType.ITEM, 2, "2"),
                new("2.3", "Nói đi đôi với làm, dám nghĩ, dám làm, dám chịu trách nhiệm; có khả năng phân tích, dự báo và đề xuất giải pháp phù hợp.", 1, CriterionType.ITEM, 3, "2"),
                new("2.4", "Có khát vọng phấn đấu, cống hiến; có khả năng quy tụ và phát huy sức mạnh của tập thể, cá nhân.", 1, CriterionType.ITEM, 4, "2"),

                new("3", "Về tự phê bình và phê bình, tự soi, tự sửa, khắc phục hạn chế, khuyết điểm", 8, CriterionType.GROUP, 3, null),
                new("3.1", "Chủ động, nghiêm túc thực hiện tự phê bình và phê bình; có tinh thần cầu thị, tiếp thu phản biện và góp ý.", 2, CriterionType.ITEM, 1, "3"),
                new("3.2", "Có kế hoạch rõ ràng và quyết liệt trong khắc phục hạn chế, khuyết điểm đã được chỉ ra.", 2, CriterionType.ITEM, 2, "3"),
                new("3.3", "Kết quả khắc phục hoàn thành từ 80% nội dung trở lên, có tiến bộ rõ ràng và không để tái diễn tồn tại.", 2, CriterionType.ITEM, 3, "3"),
                new("3.4", "Tự soi, tự sửa trên tinh thần trách nhiệm cao, không né tránh và không đổ lỗi.", 2, CriterionType.ITEM, 4, "3")
            ];
        }

        private sealed record CriterionDefinition(
            string Code,
            string Content,
            decimal MaxScore,
            CriterionType CriterionType,
            int SortOrder,
            string? ParentCode);
    }
}
