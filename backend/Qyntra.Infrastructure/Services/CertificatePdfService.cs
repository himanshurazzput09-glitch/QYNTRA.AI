using QRCoder;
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

    private static byte[]? LoadSignatureBytes()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Assets", "signature.png"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "signature.png")
        };
        var path = candidates.FirstOrDefault(File.Exists);
        return path != null ? File.ReadAllBytes(path) : null;
    }

    public byte[] GenerateVerificationQrPng(string verificationCode)
    {
        var baseUrl = (Environment.GetEnvironmentVariable("APP_PUBLIC_URL") ?? "https://qyntra-ai-cyan.vercel.app").TrimEnd('/');
        var url = $"{baseUrl}/verify-certificate?code={Uri.EscapeDataString(verificationCode)}";
        using var qrGen = new QRCodeGenerator();
        using var data = qrGen.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(8);
    }

    public byte[] GenerateCertificatePdf(CertificateDto certificate)
    {
        var perfLabel = certificate.Score >= 90 ? "Excellent" : certificate.Score >= 75 ? "Distinction" : "Verified";
        var isInternship = certificate.CertificateNumber.StartsWith("QYN-INT-", StringComparison.OrdinalIgnoreCase)
            || certificate.Title.Contains("Internship", StringComparison.OrdinalIgnoreCase);
        var qrBytes = GenerateVerificationQrPng(certificate.VerificationCode);
        var sigBytes = LoadSignatureBytes();

        if (isInternship)
        {
            return GenerateInternshipCertificatePdf(certificate, perfLabel, qrBytes, sigBytes);
        }

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(18);
                page.PageColor("#FAFBFD");
                page.DefaultTextStyle(x => x.FontColor("#0F172A").FontFamily("Lato"));

                page.Content().Border(3).BorderColor("#D4AF37").Padding(6).Border(1).BorderColor("#0B1B3B").PaddingVertical(16).PaddingHorizontal(28).Column(col =>
                {
                    col.Spacing(7);

                    // Top Header: Brand Badge & Certificate ID
                    col.Item().Row(row =>
                    {
                        row.AutoItem().Border(1).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(9).PaddingHorizontal(16).Column(b =>
                        {
                            b.Item().Row(brand =>
                            {
                                brand.AutoItem().Text("QYNTRA").FontSize(16).Bold().FontColor("#FFFFFF");
                                brand.ConstantItem(5);
                                brand.AutoItem().Background("#7C3AED").PaddingVertical(2).PaddingHorizontal(6).Text("AI").FontSize(10).Bold().FontColor("#FFFFFF");
                            });
                            b.Item().PaddingTop(2).Text("LEARN  •  ASSESS  •  GROW").FontSize(7.5f).FontColor("#CBD5E1");
                        });

                        row.RelativeItem();

                        row.AutoItem().Border(1.5f).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(9).PaddingHorizontal(16).Column(idCol =>
                        {
                            idCol.Item().AlignRight().Text("CERTIFICATE ID").FontSize(7.5f).FontColor("#D4AF37").Bold();
                            idCol.Item().AlignRight().Text(certificate.CertificateNumber).FontSize(11).Bold().FontColor("#FFFFFF");
                        });
                    });

                    // Title & Gold Ribbon
                    col.Item().PaddingTop(8).AlignCenter().Text("Certificate")
                        .FontSize(34).Bold().FontColor("#0B1B3B");

                    col.Item().AlignCenter().Background("#D4AF37").PaddingVertical(4).PaddingHorizontal(28)
                        .Text("O F   C O M P L E T I O N")
                        .FontSize(10.5f).Bold().FontColor("#0B1B3B");

                    col.Item().PaddingTop(6).AlignCenter().Text("This is to certify that")
                        .FontSize(12).FontColor("#475569");

                    col.Item().AlignCenter().Text(certificate.StudentName)
                        .FontSize(30).Bold().Italic().FontColor("#1E3A8A");

                    col.Item().AlignCenter().Width(320).LineHorizontal(1.5f).LineColor("#D4AF37");

                    col.Item().PaddingTop(6).AlignCenter().Text("has successfully completed the")
                        .FontSize(12).FontColor("#475569");

                    col.Item().AlignCenter().Text(certificate.Title)
                        .FontSize(20).Bold().FontColor("#0B1B3B");

                    col.Item().AlignCenter().Text($"with an outstanding score of {certificate.Score:F1}% and demonstrated excellent knowledge and skills.")
                        .FontSize(11).FontColor("#475569");

                    // 3-Column Structured Record Box
                    col.Item().PaddingTop(10).Border(1).BorderColor("#CBD5E1").Background("#FFFFFF").PaddingVertical(12).PaddingHorizontal(16).Row(row =>
                    {
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("SCORE ACHIEVED").FontSize(8.5f).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().PaddingTop(3).Text($"{certificate.Score:F1}%").FontSize(17).Bold().FontColor("#7C3AED");
                        });

                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("COMPLETION DATE").FontSize(8.5f).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().PaddingTop(3).Text(certificate.IssuedAt.ToString("dd MMM yyyy")).FontSize(13).Bold().FontColor("#0B1B3B");
                        });

                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("PERFORMANCE LEVEL").FontSize(8.5f).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().PaddingTop(3).Background("#7C3AED").PaddingVertical(4).PaddingHorizontal(14)
                                .Text(perfLabel).FontSize(10.5f).Bold().FontColor("#FFFFFF");
                        });
                    });

                    // Footer: Verification + QR, Gold Seal & Signature — balanced near bottom border
                    col.Item().PaddingTop(18).BorderTop(1).BorderColor("#CBD5E1").PaddingTop(12).Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor("#CBD5E1").Background("#F1F5F9").PaddingVertical(8).PaddingHorizontal(11).Row(v =>
                        {
                            v.ConstantItem(52).Height(52).Background("#FFFFFF").Padding(2).Image(qrBytes).FitArea();
                            v.ConstantItem(10);
                            v.RelativeItem().AlignMiddle().Column(c =>
                            {
                                c.Item().Text("SCAN TO VERIFY").FontSize(7.5f).Bold().FontColor("#64748B");
                                c.Item().Text(certificate.VerificationCode).FontSize(9.5f).Bold().FontColor("#0B1B3B");
                                c.Item().Text("qyntra-ai-cyan.vercel.app/verify-certificate").FontSize(6.5f).FontColor("#0284C7");
                            });
                        });

                        row.RelativeItem().AlignCenter().AlignMiddle().Border(2).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(9).PaddingHorizontal(18).Column(m =>
                        {
                            m.Item().AlignCenter().Text("VERIFIED").FontSize(10).Bold().FontColor("#D4AF37");
                            m.Item().AlignCenter().Text("QYNTRA AI").FontSize(8).Bold().FontColor("#FFFFFF");
                        });

                        row.RelativeItem().AlignRight().AlignMiddle().Column(c =>
                        {
                            if (sigBytes != null)
                                c.Item().AlignRight().Height(32).Image(sigBytes).FitArea();
                            else
                                c.Item().AlignRight().Text("Himanshu Kumar Singh").FontSize(16).Italic().Bold().FontColor("#0B1B3B");
                            c.Item().AlignRight().Width(185).LineHorizontal(1.2f).LineColor("#0B1B3B");
                            c.Item().AlignRight().PaddingTop(3).Text("Himanshu Kumar Singh").FontSize(9).Bold().FontColor("#0B1B3B");
                            c.Item().AlignRight().Text("CEO and Founder, QYNTRA AI").FontSize(8).FontColor("#64748B");
                        });
                    });

                    col.Item().PaddingTop(4).AlignCenter().Text("Official Digital Credential issued by QYNTRA AI  •  Verify authenticity anytime using the QR code above")
                        .FontSize(7.5f).FontColor("#94A3B8");
                });
            });
        }).GeneratePdf();
    }

    private static byte[] GenerateInternshipCertificatePdf(CertificateDto certificate, string perfLabel, byte[] qrBytes, byte[]? sigBytes)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            certificate.Title,
            @"^(\d+)-Month\s*(?:\((\d+)\s*Days\))?\s*Virtual Internship in\s*(.+)$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var months = match.Success ? int.Parse(match.Groups[1].Value) : 6;
        var days = match.Success && match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : (months == 12 ? 365 : months * 30);
        var domain = match.Success ? match.Groups[3].Value.Trim() : certificate.Title;
        var endDate = certificate.IssuedAt;
        var startDate = endDate.AddDays(-days);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(18);
                page.PageColor("#F8FAFC");
                page.DefaultTextStyle(x => x.FontColor("#0F172A").FontFamily("Lato"));

                page.Content().Border(3).BorderColor("#D4AF37").Padding(6).Border(1.2f).BorderColor("#0B1B3B").PaddingVertical(16).PaddingHorizontal(22).Column(col =>
                {
                    col.Spacing(6);

                    // Sleek Split Header: Compact Brand Badge + Compact ID Pill
                    col.Item().Row(row =>
                    {
                        row.AutoItem().Column(left =>
                        {
                            left.Item().Border(1).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(9).PaddingHorizontal(15).Column(b =>
                            {
                                b.Item().Row(brand =>
                                {
                                    brand.AutoItem().Text("QYNTRA").FontSize(16).Bold().FontColor("#FFFFFF");
                                    brand.ConstantItem(6);
                                    brand.AutoItem().Background("#7C3AED").PaddingVertical(2).PaddingHorizontal(7).Text("AI").FontSize(10).Bold().FontColor("#FFFFFF");
                                });
                                b.Item().PaddingTop(2).Text("LEARN  •  ASSESS  •  GROW").FontSize(7.5f).FontColor("#CBD5E1");
                            });
                        });

                        row.RelativeItem();

                        row.AutoItem().Border(1.5f).BorderColor("#D4AF37").Background("#0B1B3B").PaddingVertical(9).PaddingHorizontal(15).Column(idCol =>
                        {
                            idCol.Item().AlignRight().Text("INTERNSHIP CERTIFICATE ID").FontSize(8).FontColor("#D4AF37").Bold();
                            idCol.Item().AlignRight().Text(certificate.CertificateNumber).FontSize(11).Bold().FontColor("#FFFFFF");
                        });
                    });

                    // Ribbon & Title
                    col.Item().PaddingTop(8).AlignCenter().Text("INTERNSHIP COMPLETION CERTIFICATE")
                        .FontSize(24).Bold().FontColor("#0B1B3B");

                    col.Item().AlignCenter().Background("#10B981").PaddingVertical(4).PaddingHorizontal(24)
                        .Text($"V E R I F I E D   I N D U S T R Y   I N T E R N S H I P   •   {months}   M O N T H S   ( {days}   D A Y S )")
                        .FontSize(9).Bold().FontColor("#FFFFFF");

                    col.Item().PaddingTop(6).AlignCenter().Text("This is to proudly certify that")
                        .FontSize(11).FontColor("#475569");

                    col.Item().AlignCenter().Text(certificate.StudentName)
                        .FontSize(28).Bold().Italic().FontColor("#1E3A8A");

                    col.Item().AlignCenter().Width(300).LineHorizontal(1.5f).LineColor("#D4AF37");

                    col.Item().PaddingTop(4).AlignCenter().Text(
                        $"has successfully completed a {months}-Month ({days} Days) Virtual Internship in {domain} from {startDate:dd MMM yyyy} to {endDate:dd MMM yyyy} with QYNTRA AI.")
                        .FontSize(11).FontColor("#1E293B");

                    // Structured Internship Record Box
                    col.Item().PaddingTop(8).Border(1).BorderColor("#CBD5E1").Background("#FFFFFF").Padding(12).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("INTERNSHIP DOMAIN / TECHNOLOGY").FontSize(8).FontColor("#64748B").Bold();
                            c.Item().Text(domain).FontSize(11).Bold().FontColor("#0B1B3B");
                        });
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("INTERNSHIP DURATION").FontSize(8).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().Text($"{months} Months ({days} Days)").FontSize(11).Bold().FontColor("#10B981");
                        });
                        row.RelativeItem().AlignCenter().Column(c =>
                        {
                            c.Item().AlignCenter().Text("INTERNSHIP PERIOD").FontSize(8).FontColor("#64748B").Bold();
                            c.Item().AlignCenter().Text($"{startDate:dd MMM yyyy} - {endDate:dd MMM yyyy}").FontSize(10).Bold().FontColor("#0B1B3B");
                        });
                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text("PERFORMANCE SCORE").FontSize(8).FontColor("#64748B").Bold();
                            c.Item().AlignRight().Text($"{certificate.Score:F1}% ({perfLabel})").FontSize(11).Bold().FontColor("#7C3AED");
                        });
                    });

                    // Footer: Company Email + QR, Verification Seal & Authorized Signature
                    col.Item().PaddingTop(12).BorderTop(1).BorderColor("#CBD5E1").PaddingTop(10).Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor("#CBD5E1").Background("#F1F5F9").PaddingVertical(7).PaddingHorizontal(10).Row(v =>
                        {
                            v.ConstantItem(54).Height(54).Background("#FFFFFF").Padding(2).Image(qrBytes).FitArea();
                            v.ConstantItem(10);
                            v.RelativeItem().AlignMiddle().Column(c =>
                            {
                                c.Item().Text("SCAN QR TO VERIFY").FontSize(7.5f).Bold().FontColor("#64748B");
                                c.Item().Text("QYNTRA AI").FontSize(7.5f).Bold().FontColor("#0B1B3B");
                                c.Item().Text(certificate.VerificationCode).FontSize(9).Bold().FontColor("#0284C7");
                            });
                        });

                        row.RelativeItem().AlignCenter().AlignMiddle().Border(2).BorderColor("#10B981").Background("#0B1B3B").PaddingVertical(10).PaddingHorizontal(18).Column(m =>
                        {
                            m.Item().AlignCenter().Text("VERIFIED").FontSize(10).Bold().FontColor("#10B981");
                            m.Item().AlignCenter().Text("INTERNSHIP").FontSize(8).Bold().FontColor("#FFFFFF");
                        });

                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            if (sigBytes != null)
                                c.Item().AlignRight().Height(30).Image(sigBytes).FitArea();
                            else
                                c.Item().AlignRight().Text("Himanshu Kumar Singh").FontSize(16).Italic().Bold().FontColor("#0B1B3B");
                            c.Item().AlignRight().Width(180).LineHorizontal(1.2f).LineColor("#0B1B3B");
                            c.Item().AlignRight().PaddingTop(2).Text("Himanshu Kumar Singh").FontSize(8.5f).Bold().FontColor("#0B1B3B");
                            c.Item().AlignRight().Text("CEO and Founder, QYNTRA AI").FontSize(8).FontColor("#64748B");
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
