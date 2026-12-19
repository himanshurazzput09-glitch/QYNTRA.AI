using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;

namespace Qyntra.Infrastructure.Services;

public class CertificatePdfService : ICertificatePdfService
{
    static CertificatePdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateCertificatePdf(CertificateDto certificate)
    {
        var perfLabel = certificate.Score >= 90 ? "Excellent" : certificate.Score >= 75 ? "Distinction" : "Verified";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.PageColor("#FAFBFD");
                page.DefaultTextStyle(x => x.FontColor("#0F172A").FontFamily("Segoe UI"));

                page.Content().Border(3).BorderColor("#D4AF37").Padding(8).Border(1).BorderColor("#0B1B3B").Padding(24).Column(col =>
                {
                    col.Spacing(10);

                    // Top Header: Brand & Certificate ID
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Background("#0B1B3B").PaddingVertical(10).PaddingHorizontal(16).Column(b =>
                        {
                            b.Item().Text("QYNTRA AI").FontSize(18).Bold().FontColor("#06B6D4");
                            b.Item().Text("Learn  •  Assess  •  Grow").FontSize(9).FontColor("#E2E8F0");
                        });

                        row.ConstantItem(16);

                        row.AutoItem().Border(1.5f).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(10).PaddingHorizontal(16).Column(idCol =>
                        {
                            idCol.Item().AlignRight().Text("CERTIFICATE ID").FontSize(8).FontColor("#D4AF37").Bold();
                            idCol.Item().AlignRight().Text(certificate.CertificateNumber).FontSize(11).Bold().FontColor("#FFFFFF");
                        });
                    });

                    // Title & Gold Ribbon
                    col.Item().PaddingTop(10).AlignCenter().Text("Certificate")
                        .FontSize(34).Bold().FontColor("#0B1B3B");

                    col.Item().AlignCenter().Background("#D4AF37").PaddingVertical(4).PaddingHorizontal(28)
                        .Text("O F   C O M P L E T I O N")
                        .FontSize(11).Bold().FontColor("#0B1B3B");

                    col.Item().PaddingTop(6).AlignCenter().Text("This is to certify that")
                        .FontSize(12).FontColor("#475569");

                    col.Item().AlignCenter().Text(certificate.StudentName)
                        .FontSize(30).Bold().Italic().FontColor("#1E3A8A");

                    col.Item().AlignCenter().Width(320).LineHorizontal(1.5f).LineColor("#D4AF37");

                    col.Item().PaddingTop(4).AlignCenter().Text("has successfully completed the")
                        .FontSize(12).FontColor("#475569");

                    col.Item().AlignCenter().Text(certificate.Title)
                        .FontSize(19).Bold().FontColor("#0B1B3B");

                    col.Item().AlignCenter().Text($"with an outstanding score of {certificate.Score:F1}% and demonstrated excellent knowledge and skills.")
                        .FontSize(11).FontColor("#475569");

                    // 3-Column Metrics Row
                    col.Item().PaddingTop(14).Row(row =>
                    {
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("SCORE").FontSize(9).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().Text($"{certificate.Score:F1}%").FontSize(16).Bold().FontColor("#7C3AED");
                        });

                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("COMPLETION DATE").FontSize(9).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().Text(certificate.IssuedAt.ToString("dd MMM yyyy")).FontSize(14).Bold().FontColor("#0B1B3B");
                        });

                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("PERFORMANCE LEVEL").FontSize(9).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().Background("#7C3AED").PaddingVertical(3).PaddingHorizontal(14)
                                .Text(perfLabel).FontSize(11).Bold().FontColor("#FFFFFF");
                        });
                    });

                    // Footer: Verification, Motto & Signature
                    col.Item().PaddingTop(18).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("VERIFY CERTIFICATE").FontSize(8).Bold().FontColor("#0B1B3B");
                            c.Item().Text(certificate.VerificationCode).FontSize(10).Bold().FontColor("#06B6D4");
                            c.Item().Text("qyntra.ai/verify-certificate").FontSize(8).FontColor("#64748B");
                        });

                        row.RelativeItem().AlignCenter().AlignMiddle().Border(1.5f).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(8).PaddingHorizontal(18).Column(m =>
                        {
                            m.Item().AlignCenter().Text("Keep Learning.").FontSize(10).Bold().FontColor("#F8FAFC");
                            m.Item().AlignCenter().Text("Achieve More.").FontSize(10).Bold().FontColor("#D4AF37");
                        });

                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text("Himanshu Kumar Singh").FontSize(16).Italic().Bold().FontColor("#0B1B3B");
                            c.Item().AlignRight().Width(170).LineHorizontal(1).LineColor("#0B1B3B");
                            c.Item().AlignRight().Text("Founder & Lead Architect · QYNTRA AI").FontSize(8).FontColor("#475569");
                        });
                    });
                });
            });
        }).GeneratePdf();
    }

    public byte[] GenerateInterviewReportPdf(InterviewSessionDto session, string candidateName)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.PageColor("#0B1020");
                page.DefaultTextStyle(x => x.FontColor("#F9FAFB").FontSize(10));

                page.Content().Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("QYNTRA AI — INTERVIEW REPORT").FontSize(18).Bold().FontColor("#06B6D4");
                        row.AutoItem().Text(DateTime.UtcNow.ToString("yyyy-MM-dd")).FontSize(9).FontColor("#9CA3AF");
                    });

                    col.Item().Text($"Candidate: {candidateName} | Role: {session.JobRole} ({session.Category})").FontSize(11).SemiBold();
                    col.Item().Text($"Difficulty: {session.Difficulty} | Type: {session.InterviewType} | Experience: {session.ExperienceLevel}").FontSize(9).FontColor("#9CA3AF");
                    col.Item().Text($"Overall Score: {session.OverallScore:F1}%").FontSize(14).Bold().FontColor("#10B981");

                    if (!string.IsNullOrWhiteSpace(session.FeedbackSummary))
                        col.Item().Text(session.FeedbackSummary).FontSize(10).FontColor("#E5E7EB");

                    col.Item().PaddingTop(8).Text("Question Breakdown").FontSize(12).Bold().FontColor("#7C3AED");

                    foreach (var q in session.Questions.Where(x => x.Answer != null))
                    {
                        col.Item().Border(1).BorderColor("#1F2937").Padding(10).Column(qc =>
                        {
                            qc.Spacing(4);
                            qc.Item().Text($"Q{q.OrderIndex}. {q.QuestionText}").SemiBold();
                            qc.Item().Text($"Score: {q.Answer!.ScoreOutOf10:F1}/10 (Tech: {q.Answer.TechnicalScore:F0}% | Comm: {q.Answer.CommunicationScore:F0}%)").FontColor("#06B6D4");
                            qc.Item().Text($"Feedback: {q.Answer.TechnicalFeedback}").FontSize(9).FontColor("#9CA3AF");
                            qc.Item().Text($"Improved Sample: {q.Answer.SuggestedImprovedAnswer}").FontSize(9).FontColor("#10B981");
                        });
                    }
                });
            });
        }).GeneratePdf();
    }

    public byte[] GenerateInvoicePdf(string invoiceNumber, string customerName, string customerEmail, string planName, decimal amountRupees, string currency, DateTime issuedAt, string paymentId)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.PageColor("#FFFFFF");
                page.DefaultTextStyle(x => x.FontColor("#0F172A").FontSize(10));

                page.Content().Column(col =>
                {
                    col.Spacing(14);
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(b =>
                        {
                            b.Item().Text("QYNTRA AI").FontSize(20).Bold().FontColor("#7C3AED");
                            b.Item().Text("Tax Invoice / Subscription Receipt").FontSize(10).FontColor("#64748B");
                        });
                        row.AutoItem().Column(r =>
                        {
                            r.Item().AlignRight().Text($"Invoice #: {invoiceNumber}").Bold();
                            r.Item().AlignRight().Text($"Date: {issuedAt:dd MMM yyyy}").FontColor("#64748B");
                        });
                    });

                    col.Item().LineHorizontal(1).LineColor("#E2E8F0");

                    col.Item().Column(c =>
                    {
                        c.Item().Text("BILLED TO").FontSize(8).Bold().FontColor("#64748B");
                        c.Item().Text(customerName).FontSize(12).Bold();
                        c.Item().Text(customerEmail).FontColor("#475569");
                    });

                    col.Item().Border(1).BorderColor("#CBD5E1").Padding(14).Row(row =>
                    {
                        row.RelativeItem().Column(p =>
                        {
                            p.Item().Text("SUBSCRIPTION PLAN").FontSize(8).Bold().FontColor("#64748B");
                            p.Item().Text($"QYNTRA AI — {planName} Plan").FontSize(12).Bold();
                            p.Item().Text($"Razorpay Payment ID: {paymentId}").FontSize(9).FontColor("#475569");
                        });
                        row.AutoItem().AlignMiddle().Text($"{currency} {amountRupees:F2}").FontSize(16).Bold().FontColor("#10B981");
                    });

                    col.Item().PaddingTop(12).Text("Status: PAID & VERIFIED").Bold().FontColor("#10B981");
                    col.Item().Text("Issued by QYNTRA AI • Support: qyntraa@gmail.com").FontSize(9).FontColor("#64748B");
                });
            });
        }).GeneratePdf();
    }
}
