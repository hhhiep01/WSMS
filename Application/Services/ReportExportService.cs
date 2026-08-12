using Application.Common;
using Application.Interface;
using Application.Response;
using Application.Response.Report;
using ClosedXML.Excel;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text;

namespace Application.Services
{
    public class ReportExportService : IReportExportService
    {
        private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private const decimal CommonMaxScore = 30;
        private const decimal TaskMaxScore = 70;
        private const decimal TotalMaxScore = 100;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;

        public ReportExportService(IUnitOfWork unitOfWork, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
        }

        public async Task<ApiResponse> ExportEmployeeEvaluationAsync(Guid periodId, Guid userId)
        {
            var response = new ApiResponse();
            var access = await ValidateAccessAsync(periodId, userId);
            if (access.ErrorResponse != null)
            {
                return access.ErrorResponse;
            }

            var period = access.Period!;
            var result = access.Result!;
            var scores = await _unitOfWork.EmployeeCriterionScores.GetByPeriodUserAsync(periodId, userId);
            var criteria = await _unitOfWork.CommonCriteria.GetAllAsync(
                x => x.OrganizationId == period.OrganizationId && x.IsActive,
                pageIndex: 1,
                pageSize: int.MaxValue);
            var tasks = await GetTasksAsync(periodId, userId);
            var workbook = BuildEmployeeWorkbook(period, result, scores, criteria, tasks);

            return response.SetOk(new ReportFileResult
            {
                Content = ToBytes(workbook),
                ContentType = ExcelContentType,
                FileName = $"DanhGia_{SafeFilePart(access.User!.FullName, "NhanVien")}_{SafeFilePart(period.Name, "KyDanhGia")}.xlsx"
            });
        }

        public async Task<ApiResponse> ExportPeriodEvaluationAsync(Guid periodId)
        {
            var response = new ApiResponse();
            var access = await ValidateAccessAsync(periodId, null);
            if (access.ErrorResponse != null)
            {
                return access.ErrorResponse;
            }

            var period = access.Period!;
            var results = await _unitOfWork.EmployeePeriodResults.GetAllAsync(
                x => x.PeriodId == periodId,
                query => query.Include(x => x.User),
                pageIndex: 1,
                pageSize: int.MaxValue);
            var workbook = BuildSummaryWorkbook(period, results);

            return response.SetOk(new ReportFileResult
            {
                Content = ToBytes(workbook),
                ContentType = ExcelContentType,
                FileName = $"TongHopDanhGia_{SafeFilePart(period.Name, "KyDanhGia")}.xlsx"
            });
        }

        private async Task<ReportAccess> ValidateAccessAsync(Guid periodId, Guid? userId)
        {
            var access = new ReportAccess();
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Unauthorized, false, "User claim not found");
                return access;
            }

            var manager = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (manager == null)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden, false, "Current user was not found");
                return access;
            }

            var role = manager.Role?.Code;
            if (!IsReportRole(role))
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden, false, "Only ADMIN, TP or PP can export evaluation reports");
                return access;
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId);
            if (period == null)
            {
                access.ErrorResponse = response.SetNotFound(message: "Evaluation period not found");
                return access;
            }

            if (!IsAdmin(role) && manager.OrganizationId != period.OrganizationId)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden, false, "You can only export reports in your organization");
                return access;
            }

            access.Period = period;
            access.User = manager;

            if (!userId.HasValue)
            {
                return access;
            }

            var result = await _unitOfWork.EmployeePeriodResults.GetAsync(
                x => x.PeriodId == periodId && x.UserId == userId.Value,
                query => query
                    .Include(x => x.User).ThenInclude(x => x.Organization)
                    .Include(x => x.Reviewer));
            if (result == null)
            {
                access.ErrorResponse = response.SetNotFound(message: "Employee period result not found");
                return access;
            }

            if (result.User.OrganizationId != period.OrganizationId)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden, false, "Employee does not belong to this evaluation period organization");
                return access;
            }

            access.Result = result;
            access.User = result.User;
            return access;
        }

        private async Task<List<WorkTask>> GetTasksAsync(Guid periodId, Guid userId)
        {
            return await _unitOfWork.WorkTasks.GetAllAsync(
                x => x.PeriodId == periodId && x.AssigneeId == userId,
                query => query
                    .Include(x => x.Evaluations).ThenInclude(x => x.Evaluator)
                    .Include(x => x.WorkTemplate).ThenInclude(x => x!.WorkCategory)
                    .Include(x => x.Evidences),
                pageIndex: 1,
                pageSize: int.MaxValue);
        }

        private static XLWorkbook BuildEmployeeWorkbook(
            EvaluationPeriod period,
            EmployeePeriodResult result,
            List<EmployeeCriterionScore> scores,
            List<CommonCriterion> criteria,
            List<WorkTask> tasks)
        {
            return BuildTemplateLikeEmployeeWorkbook(period, result, scores, criteria, tasks);
            /*
             * The legacy inline layout remains below as a reference while the
             * customer workbook template is not available in this repository.
             */
            #pragma warning disable CS0162
            var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Đánh giá chi tiết");
            ConfigureSheet(sheet);
            var row = 1;

            sheet.Cell(row, 1).Value = "ĐÁNH GIÁ KẾT QUẢ THỰC HIỆN NHIỆM VỤ";
            MergeTitle(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Nhân viên", result.User.FullName);
            WriteInfo(sheet, ref row, "Kỳ đánh giá", period.Name);
            WriteInfo(sheet, ref row, "Trạng thái", StatusLabel(result.Status));

            row++;
            sheet.Cell(row, 1).Value = "A. NHÓM TIÊU CHÍ CHUNG - 30 ĐIỂM";
            MergeSection(sheet, row++, 1, 6);
            WriteHeader(sheet, row++, "STT", "Nội dung tiêu chí", "Điểm tối đa", "Đảm bảo / Không đảm bảo", "Điểm tự đánh giá", "Ghi chú");

            var scoreById = scores.ToDictionary(x => x.CriterionId);
            var criteriaByParent = criteria
                .Where(x => x.ParentId.HasValue)
                .GroupBy(x => x.ParentId!.Value)
                .ToDictionary(x => x.Key, x => x.OrderBy(c => c.SortOrder).ThenBy(c => c.Code).ToList());
            var itemNumber = 1;
            foreach (var criterion in criteria
                .Where(x => !x.ParentId.HasValue)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code))
            {
                WriteCriterionRows(sheet, ref row, criterion, criteriaByParent, scoreById, ref itemNumber);
            }

            row++;
            WriteSummaryRow(sheet, row++, "Tổng A", result.CommonScore, CommonMaxScore, 6);

            row++;
            sheet.Cell(row, 1).Value = "B. KẾT QUẢ THỰC HIỆN NHIỆM VỤ ĐƯỢC GIAO - 70 ĐIỂM";
            MergeSection(sheet, row++, 1, 13);
            WriteHeader(sheet, row++, "STT", "Tên công việc", "Loại công việc", "Kết quả mong đợi", "Ngày giao", "Hạn hoàn thành", "Ngày hoàn thành", "Điểm chuẩn", "Độ khó", "Tiến độ", "Chất lượng", "Điểm thực hiện", "Điểm quy đổi", "Trạng thái");

            var taskNumber = 1;
            foreach (var task in tasks.OrderBy(x => x.AssignedDate).ThenBy(x => x.Title))
            {
                var evaluation = FinalEvaluation(task);
                sheet.Cell(row, 1).Value = taskNumber++;
                sheet.Cell(row, 2).Value = task.Title;
                sheet.Cell(row, 3).Value = WorkTypeLabel(task.WorkType);
                sheet.Cell(row, 4).Value = task.ExpectedOutput;
                sheet.Cell(row, 5).Value = task.AssignedDate.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 6).Value = task.DueDate.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 7).Value = task.CompletedDate?.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 8).Value = task.BaseScore;
                sheet.Cell(row, 9).Value = task.DifficultyPercent / 100m;
                sheet.Cell(row, 10).Value = evaluation?.ProgressPercent ?? task.ProgressPercent;
                sheet.Cell(row, 11).Value = evaluation?.QualityPercent;
                sheet.Cell(row, 12).Value = evaluation?.ActualScore;
                sheet.Cell(row, 13).Value = evaluation?.ConvertedScore;
                sheet.Cell(row, 14).Value = TaskStatusLabel(task.Status);
                row++;
            }

            row++;
            WriteSummaryRow(sheet, row++, "Tổng B", result.TaskScore, TaskMaxScore, 14);
            WriteSummaryRow(sheet, row++, "TỔNG ĐIỂM A + B", result.TotalScore, TotalMaxScore, 14);

            row += 1;
            sheet.Cell(row, 1).Value = "II. TỰ ĐỀ XUẤT XẾP LOẠI MỨC CHẤT LƯỢNG";
            MergeSection(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Xếp loại tự đề xuất", RatingLabel(result.SelfProposedRating));

            row++;
            sheet.Cell(row, 1).Value = "III. NHẬN XÉT, ĐÁNH GIÁ CỦA CẤP CÓ THẨM QUYỀN";
            MergeSection(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Điểm quản lý", result.ManagerScore?.ToString("0.00", CultureInfo.InvariantCulture));
            WriteInfo(sheet, ref row, "Xếp loại quản lý", RatingLabel(result.ManagerProposedRating));
            WriteInfo(sheet, ref row, "Đánh giá nhiệm vụ then chốt", result.KeyTaskAssessment);
            WriteInfo(sheet, ref row, "Người đánh giá", result.Reviewer?.FullName);
            WriteInfo(sheet, ref row, "Thời gian đánh giá", result.ReviewedAt?.ToString("dd/MM/yyyy HH:mm"));

            FormatWorksheet(sheet, 14);
            return workbook;
            #pragma warning restore CS0162
        }

        private static XLWorkbook BuildTemplateLikeEmployeeWorkbook(
            EvaluationPeriod period,
            EmployeePeriodResult result,
            List<EmployeeCriterionScore> scores,
            List<CommonCriterion> criteria,
            List<WorkTask> tasks)
        {
            var workbook = new XLWorkbook();
            BuildKpiSheet(workbook, period, result, tasks);
            BuildSelfEvaluationSheet(workbook, period, result, scores, criteria);
            return workbook;
        }

        private static void BuildKpiSheet(
            XLWorkbook workbook,
            EvaluationPeriod period,
            EmployeePeriodResult result,
            List<WorkTask> tasks)
        {
            var sheet = workbook.Worksheets.Add("BẢNG KPI");
            ConfigureSheet(sheet);
            var row = 1;
            sheet.Cell(row, 1).Value = "BẢNG KPI KẾT QUẢ THỰC HIỆN NHIỆM VỤ";
            MergeTitle(sheet, row++, 1, 16);
            WriteInfo(sheet, ref row, "Họ và tên", result.User.FullName);
            WriteInfo(sheet, ref row, "Đơn vị công tác", result.User.Organization?.Name);
            WriteInfo(sheet, ref row, "Kỳ đánh giá", period.Name);
            row++;
            WriteHeader(sheet, row++,
                "STT", "Nhóm công việc", "Tên công việc / Nội dung công việc", "Kết quả đầu ra",
                "Loại công việc", "Ngày giao", "Hạn hoàn thành", "Ngày hoàn thành", "Điểm chuẩn",
                "Hệ số độ khó", "Tiến độ", "Chất lượng", "Điểm thực hiện", "Điểm quy đổi",
                "Minh chứng / Văn bản liên quan", "Trạng thái");

            var number = 1;
            foreach (var task in tasks.OrderBy(x => x.AssignedDate).ThenBy(x => x.Title))
            {
                var evaluation = FinalEvaluation(task);
                var evidence = string.Join("; ", task.Evidences
                    .Select(x => x.Description ?? x.DocumentNumber ?? x.FileName)
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
                sheet.Cell(row, 1).Value = number++;
                sheet.Cell(row, 2).Value = task.WorkTemplate?.WorkCategory?.Name;
                sheet.Cell(row, 3).Value = task.Title;
                sheet.Cell(row, 4).Value = task.ExpectedOutput;
                sheet.Cell(row, 5).Value = WorkTypeLabel(task.WorkType);
                sheet.Cell(row, 6).Value = task.AssignedDate.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 7).Value = task.DueDate.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 8).Value = task.CompletedDate?.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 9).Value = task.BaseScore;
                sheet.Cell(row, 10).Value = task.DifficultyPercent / 100m;
                sheet.Cell(row, 11).Value = evaluation?.ProgressPercent ?? task.ProgressPercent;
                sheet.Cell(row, 12).Value = evaluation?.QualityPercent;
                sheet.Cell(row, 13).Value = evaluation?.ActualScore;
                sheet.Cell(row, 14).Value = evaluation?.ConvertedScore;
                sheet.Cell(row, 15).Value = evidence;
                sheet.Cell(row, 16).Value = TaskStatusLabel(task.Status);
                row++;
            }

            row++;
            WriteSummaryRow(sheet, row, "B. KẾT QUẢ THỰC HIỆN NHIỆM VỤ ĐƯỢC GIAO", result.TaskScore, TaskMaxScore, 16);
            FormatWorksheet(sheet, 16);
        }

        private static void BuildSelfEvaluationSheet(
            XLWorkbook workbook,
            EvaluationPeriod period,
            EmployeePeriodResult result,
            List<EmployeeCriterionScore> scores,
            List<CommonCriterion> criteria)
        {
            var sheet = workbook.Worksheets.Add("BẢN TỰ ĐÁNH GIÁ, XẾP LOẠI");
            ConfigureSheet(sheet);
            var row = 1;
            sheet.Cell(row, 1).Value = "SỞ XÂY DỰNG THÀNH PHỐ HỒ CHÍ MINH";
            sheet.Cell(row++, 4).Value = "CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM";
            sheet.Cell(row, 1).Value = "TRUNG TÂM QUẢN LÝ ĐƯỜNG THỦY";
            sheet.Cell(row++, 4).Value = "Độc lập - Tự do - Hạnh phúc";
            row++;
            sheet.Cell(row, 1).Value = "BẢN TỰ ĐÁNH GIÁ, XẾP LOẠI CỦA CÁ NHÂN";
            MergeTitle(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Họ và tên", result.User.FullName);
            WriteInfo(sheet, ref row, "Chức vụ", string.Empty);
            WriteInfo(sheet, ref row, "Đơn vị công tác", result.User.Organization?.Name);
            WriteInfo(sheet, ref row, "Kỳ đánh giá", period.Name);
            row++;

            sheet.Cell(row, 1).Value = "I. TỰ ĐÁNH GIÁ KẾT QUẢ THỰC HIỆN NHIỆM VỤ";
            MergeSection(sheet, row++, 1, 6);
            sheet.Cell(row, 1).Value = "A. NHÓM TIÊU CHÍ CHUNG - 30 ĐIỂM";
            MergeSection(sheet, row++, 1, 6);
            WriteHeader(sheet, row++, "STT", "Mã / Nội dung tiêu chí", "Điểm tối đa", "Đảm bảo / Không đảm bảo", "Điểm tự đánh giá", "Ghi chú");

            var scoreById = scores.ToDictionary(x => x.CriterionId);
            var criteriaByParent = criteria
                .Where(x => x.ParentId.HasValue)
                .GroupBy(x => x.ParentId!.Value)
                .ToDictionary(x => x.Key, x => x.OrderBy(c => c.SortOrder).ThenBy(c => c.Code).ToList());
            var itemNumber = 1;
            foreach (var criterion in criteria.Where(x => !x.ParentId.HasValue).OrderBy(x => x.SortOrder).ThenBy(x => x.Code))
            {
                WriteCriterionRows(sheet, ref row, criterion, criteriaByParent, scoreById, ref itemNumber);
            }

            row++;
            WriteSummaryRow(sheet, row++, "Tổng A", result.CommonScore, CommonMaxScore, 6);
            WriteSummaryRow(sheet, row++, "B. KẾT QUẢ THỰC HIỆN NHIỆM VỤ ĐƯỢC GIAO", result.TaskScore, TaskMaxScore, 6);
            WriteSummaryRow(sheet, row++, "TỔNG ĐIỂM A + B", result.TotalScore, TotalMaxScore, 6);

            row++;
            sheet.Cell(row, 1).Value = "II. TỰ ĐỀ XUẤT XẾP LOẠI MỨC CHẤT LƯỢNG";
            MergeSection(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Xếp loại tự đề xuất", RatingLabel(result.SelfProposedRating));

            row++;
            sheet.Cell(row, 1).Value = "III. NHẬN XÉT, ĐÁNH GIÁ CỦA CẤP CÓ THẨM QUYỀN";
            MergeSection(sheet, row++, 1, 6);
            WriteInfo(sheet, ref row, "Điểm quản lý", result.ManagerScore?.ToString("0.00", CultureInfo.InvariantCulture));
            WriteInfo(sheet, ref row, "Xếp loại quản lý", RatingLabel(result.ManagerProposedRating));
            WriteInfo(sheet, ref row, "Đánh giá nhiệm vụ then chốt", result.KeyTaskAssessment);
            WriteInfo(sheet, ref row, "Người đánh giá", result.Reviewer?.FullName);
            WriteInfo(sheet, ref row, "Thời gian đánh giá", result.ReviewedAt?.ToString("dd/MM/yyyy HH:mm"));
            FormatWorksheet(sheet, 6);
        }

        private static XLWorkbook BuildSummaryWorkbook(EvaluationPeriod period, List<EmployeePeriodResult> results)
        {
            var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Tổng hợp đánh giá");
            ConfigureSheet(sheet);
            var row = 1;
            sheet.Cell(row, 1).Value = "TỔNG HỢP ĐÁNH GIÁ KỲ ĐÁNH GIÁ";
            MergeTitle(sheet, row++, 1, 9);
            WriteInfo(sheet, ref row, "Kỳ đánh giá", period.Name);
            WriteInfo(sheet, ref row, "Trạng thái", PeriodStatusLabel(period.Status));
            row++;
            WriteHeader(sheet, row++, "STT", "Họ và tên", "Điểm tiêu chí chung /30", "Điểm công việc /70", "Tổng điểm /100", "Cá nhân tự đề xuất", "Điểm quản lý", "Xếp loại quản lý", "Đánh giá nhiệm vụ then chốt", "Trạng thái");

            var number = 1;
            foreach (var result in results.OrderBy(x => x.User.FullName).ThenBy(x => x.UserId))
            {
                sheet.Cell(row, 1).Value = number++;
                sheet.Cell(row, 2).Value = result.User.FullName;
                sheet.Cell(row, 3).Value = result.CommonScore;
                sheet.Cell(row, 4).Value = result.TaskScore;
                sheet.Cell(row, 5).Value = result.TotalScore;
                sheet.Cell(row, 6).Value = RatingLabel(result.SelfProposedRating);
                sheet.Cell(row, 7).Value = result.ManagerScore;
                sheet.Cell(row, 8).Value = RatingLabel(result.ManagerProposedRating);
                sheet.Cell(row, 9).Value = result.KeyTaskAssessment;
                sheet.Cell(row, 10).Value = StatusLabel(result.Status);
                row++;
            }

            FormatWorksheet(sheet, 10);
            return workbook;
        }

        private static void WriteCriterionRows(
            IXLWorksheet sheet,
            ref int row,
            CommonCriterion criterion,
            Dictionary<Guid, List<CommonCriterion>> childrenByParent,
            Dictionary<Guid, EmployeeCriterionScore> scoreById,
            ref int itemNumber)
        {
            if (criterion.CriterionType == CriterionType.GROUP)
            {
                sheet.Cell(row, 1).Value = $"{criterion.Code}. {criterion.Content}";
                sheet.Range(row, 1, row, 6).Merge();
                sheet.Range(row, 1, row, 6).Style.Font.Bold = true;
                sheet.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.LightGray;
                row++;
            }
            else
            {
                scoreById.TryGetValue(criterion.Id, out var score);
                sheet.Cell(row, 1).Value = itemNumber++;
                sheet.Cell(row, 2).Value = $"{criterion.Code}. {criterion.Content}";
                sheet.Cell(row, 3).Value = criterion.MaxScore;
                sheet.Cell(row, 4).Value = score == null ? null : score.IsMet ? "Đảm bảo" : "Không đảm bảo";
                sheet.Cell(row, 5).Value = score?.SelfScore ?? 0;
                sheet.Cell(row, 6).Value = score?.SelfNote;
                row++;
            }

            if (childrenByParent.TryGetValue(criterion.Id, out var children))
            {
                foreach (var child in children)
                {
                    WriteCriterionRows(sheet, ref row, child, childrenByParent, scoreById, ref itemNumber);
                }
            }
        }

        private static TaskEvaluation? FinalEvaluation(WorkTask task)
        {
            return task.Evaluations
                .Where(x => x.IsFinal && x.Decision == EvaluationDecision.APPROVED)
                .OrderByDescending(x => x.EvaluationRound)
                .FirstOrDefault();
        }

        private static void ConfigureSheet(IXLWorksheet sheet)
        {
            sheet.Style.Font.FontName = "Arial";
            sheet.Style.Font.FontSize = 10;
        }

        private static void MergeTitle(IXLWorksheet sheet, int row, int firstColumn, int lastColumn)
        {
            var range = sheet.Range(row, firstColumn, row, lastColumn);
            range.Merge();
            range.Style.Font.Bold = true;
            range.Style.Font.FontSize = 14;
            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        private static void MergeSection(IXLWorksheet sheet, int row, int firstColumn, int lastColumn)
        {
            var range = sheet.Range(row, firstColumn, row, lastColumn);
            range.Merge();
            range.Style.Font.Bold = true;
            range.Style.Fill.BackgroundColor = XLColor.LightBlue;
        }

        private static void WriteHeader(IXLWorksheet sheet, int row, params string[] headers)
        {
            for (var index = 0; index < headers.Length; index++)
            {
                var cell = sheet.Cell(row, index + 1);
                cell.Value = headers[index];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.WrapText = true;
            }
        }

        private static void WriteInfo(IXLWorksheet sheet, ref int row, string label, string? value)
        {
            sheet.Cell(row, 1).Value = label;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 2).Value = value;
            sheet.Range(row, 2, row, 6).Merge();
            row++;
        }

        private static void WriteSummaryRow(IXLWorksheet sheet, int row, string label, decimal score, decimal maxScore, int lastColumn)
        {
            sheet.Cell(row, 1).Value = label;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 2).Value = score;
            sheet.Cell(row, 3).Value = $"/ {maxScore:0.##}";
            sheet.Range(row, 1, row, lastColumn).Style.Font.Bold = true;
        }

        private static void FormatWorksheet(IXLWorksheet sheet, int lastColumn)
        {
            var used = sheet.RangeUsed();
            if (used == null)
            {
                return;
            }

            used.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            used.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            used.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            used.Style.Alignment.WrapText = true;
            sheet.SheetView.FreezeRows(used.FirstRow().RowNumber());

            for (var column = 1; column <= lastColumn; column++)
            {
                sheet.Column(column).AdjustToContents(1, Math.Min(used.LastRow().RowNumber(), 100));
            }

            foreach (var column in new[] { 2, 4, 9 })
            {
                if (column <= lastColumn)
                {
                    sheet.Column(column).Width = Math.Min(Math.Max(sheet.Column(column).Width, 18), 45);
                }
            }

            foreach (var cell in used.Cells())
            {
                if (cell.DataType == XLDataType.Number)
                {
                    cell.Style.NumberFormat.Format = "0.00";
                }
                else if (cell.DataType == XLDataType.DateTime)
                {
                    cell.Style.NumberFormat.Format = "dd/MM/yyyy";
                }
            }
        }

        private static byte[] ToBytes(XLWorkbook workbook)
        {
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static string SafeFilePart(string? value, string fallback)
        {
            var normalized = RemoveDiacritics(string.IsNullOrWhiteSpace(value) ? fallback : value.Trim());
            var invalid = new string(Path.GetInvalidFileNameChars());
            var builder = new StringBuilder();
            foreach (var character in normalized)
            {
                builder.Append(char.IsWhiteSpace(character) ? '_' : invalid.Contains(character) ? '_' : character);
            }

            return builder.Length == 0 ? fallback : builder.ToString();
        }

        private static string RemoveDiacritics(string value)
        {
            return string.Concat(value.Normalize(NormalizationForm.FormD)
                .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
                .Normalize(NormalizationForm.FormC);
        }

        private static bool IsReportRole(string? role)
        {
            return IsAdmin(role)
                || string.Equals(role, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "PP", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAdmin(string? role) => string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase);

        private static string RatingLabel(PerformanceRating? rating) => rating switch
        {
            PerformanceRating.EXCELLENT => "Hoàn thành xuất sắc nhiệm vụ",
            PerformanceRating.GOOD => "Hoàn thành tốt nhiệm vụ",
            PerformanceRating.COMPLETED => "Hoàn thành nhiệm vụ",
            PerformanceRating.NOT_COMPLETED => "Không hoàn thành nhiệm vụ",
            _ => string.Empty
        };

        private static string WorkTypeLabel(WorkType type) => type switch
        {
            WorkType.REGULAR => "Thường xuyên",
            WorkType.AD_HOC => "Đột xuất",
            _ => type.ToString()
        };

        private static string TaskStatusLabel(WorkTaskStatus status) => status switch
        {
            WorkTaskStatus.NEW => "Mới",
            WorkTaskStatus.IN_PROGRESS => "Đang thực hiện",
            WorkTaskStatus.WAITING_EVALUATION => "Chờ đánh giá",
            WorkTaskStatus.REVISION_REQUIRED => "Yêu cầu chỉnh sửa",
            WorkTaskStatus.COMPLETED => "Hoàn thành",
            WorkTaskStatus.CANCELLED => "Đã hủy",
            _ => status.ToString()
        };

        private static string StatusLabel(EmployeeEvaluationStatus status) => status switch
        {
            EmployeeEvaluationStatus.DRAFT => "Nháp",
            EmployeeEvaluationStatus.SUBMITTED => "Đã gửi",
            EmployeeEvaluationStatus.REVIEWED => "Đã đánh giá",
            EmployeeEvaluationStatus.LOCKED => "Đã khóa",
            _ => status.ToString()
        };

        private static string PeriodStatusLabel(PeriodStatus status) => status switch
        {
            PeriodStatus.DRAFT => "Nháp",
            PeriodStatus.ACTIVE => "Đang hoạt động",
            PeriodStatus.CLOSED => "Đã đóng",
            PeriodStatus.EVALUATING => "Đang đánh giá",
            PeriodStatus.LOCKED => "Đã khóa",
            _ => status.ToString()
        };

        private sealed class ReportAccess
        {
            public EvaluationPeriod? Period { get; set; }
            public UserAccount? User { get; set; }
            public EmployeePeriodResult? Result { get; set; }
            public ApiResponse? ErrorResponse { get; set; }
        }
    }
}
