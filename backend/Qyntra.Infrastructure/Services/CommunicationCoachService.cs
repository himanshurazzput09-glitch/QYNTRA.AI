using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Infrastructure.Data;

namespace Qyntra.Infrastructure.Services;

public class CommunicationCoachService : ICommunicationCoachService
{
    private readonly QyntraDbContext _db;
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<CommunicationCoachService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private static readonly HashSet<string> ValidModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "conversation", "voice", "pronunciation", "grammar", "confidence", "interview", "public_speaking"
    };

    private static readonly HashSet<string> ValidLevels = new(StringComparer.OrdinalIgnoreCase)
    {
        "beginner", "intermediate", "advanced"
    };

    private static readonly HashSet<string> ValidLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "en", "hi", "hinglish"
    };

    public CommunicationCoachService(QyntraDbContext db, HttpClient http, IConfiguration config, ILogger<CommunicationCoachService> logger)
    {
        _db = db;
        _http = http;
        _config = config;
        _logger = logger;
    }

    private string? GetApiKey()
    {
        var key = _config["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }

    private string GetModel()
    {
        var m = _config["Gemini:Model"] ?? Environment.GetEnvironmentVariable("GEMINI_MODEL");
        return string.IsNullOrWhiteSpace(m) ? "gemini-3.1-flash-lite" : m.Trim();
    }

    private int GetDailyLimit()
    {
        if (int.TryParse(_config["Communication:DailyTurnLimit"], out var lim) && lim > 0)
            return lim;
        return 100;
    }

    private async Task<int> GetTodayUsageAsync(Guid userId)
    {
        var today = DateTime.UtcNow.Date;
        return await _db.CommunicationTurns
            .AsNoTracking()
            .CountAsync(t => t.Role == "user" && t.CreatedAt >= today && t.Session.UserId == userId);
    }

    public async Task<CoachStatusDto> GetStatusAsync(Guid userId)
    {
        var configured = GetApiKey() != null;
        return new CoachStatusDto(
            AiConfigured: configured,
            Model: GetModel(),
            DailyUsed: await GetTodayUsageAsync(userId),
            DailyLimit: GetDailyLimit(),
            IsFreeForAllStudents: true,
            ConfigNotice: configured
                ? null
                : "Gemini API key is not configured on the server yet. Set Gemini:ApiKey (or GEMINI_API_KEY) for live AI coaching feedback."
        );
    }

    public async Task<List<CoachSessionDto>> GetSessionsAsync(Guid userId)
    {
        return await _db.CommunicationSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Take(30)
            .Select(s => MapSession(s))
            .ToListAsync();
    }

    public async Task<CoachSessionDetailDto> GetSessionAsync(Guid userId, Guid sessionId)
    {
        var s = await _db.CommunicationSessions
            .Include(x => x.Turns.OrderBy(t => t.CreatedAt))
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId);

        if (s == null) throw new KeyNotFoundException("Practice session not found.");
        return new CoachSessionDetailDto(MapSession(s), s.Turns.Select(MapTurn).ToList());
    }

    public async Task<CoachSessionDetailDto> StartSessionAsync(Guid userId, StartCoachSessionRequest request, CancellationToken ct = default)
    {
        var mode = NormalizeMode(request.Mode);
        var level = NormalizeLevel(request.Level);
        var lang = NormalizeLanguage(request.Language);
        var topic = string.IsNullOrWhiteSpace(request.Topic) ? "Daily English Conversation" : request.Topic.Trim();

        var session = new CommunicationSession
        {
            UserId = userId,
            Mode = mode,
            Topic = topic[..Math.Min(topic.Length, 160)],
            Level = level,
            Language = lang,
            Status = "Active"
        };
        _db.CommunicationSessions.Add(session);

        var openingText = BuildOpeningMessage(mode, topic, level, lang, request.TargetSkills);
        var coachTurn = new CommunicationTurn
        {
            SessionId = session.Id,
            Role = "coach",
            OriginalText = openingText,
            WordCount = CountWords(openingText)
        };
        _db.CommunicationTurns.Add(coachTurn);
        await _db.SaveChangesAsync(ct);

        return new CoachSessionDetailDto(MapSession(session), new List<CoachTurnDto> { MapTurn(coachTurn) });
    }

    public async Task<SendCoachTurnResponse> SendTurnAsync(Guid userId, Guid sessionId, SendCoachTurnRequest request, CancellationToken ct = default)
    {
        var session = await _db.CommunicationSessions
            .Include(s => s.Turns.OrderBy(t => t.CreatedAt))
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);

        if (session == null) throw new KeyNotFoundException("Practice session not found.");

        var used = await GetTodayUsageAsync(userId);
        var limit = GetDailyLimit();
        if (used >= limit)
            throw new InvalidOperationException($"Daily free limit ({limit} turns) reached for today to prevent abuse. Keep practicing tomorrow—it stays 100% free!");

        var cleanText = request.Text.Trim();
        var wordCount = CountWords(cleanText);

        var userTurn = new CommunicationTurn
        {
            SessionId = session.Id,
            Role = "user",
            OriginalText = cleanText,
            WasVoiceInput = request.WasVoiceInput,
            WordCount = wordCount
        };
        _db.CommunicationTurns.Add(userTurn);

        session.TurnsCount += 1;
        if (request.ElapsedSeconds > session.DurationSeconds)
            session.DurationSeconds = request.ElapsedSeconds;
        session.UpdatedAt = DateTime.UtcNow;

        var apiKey = GetApiKey();
        CoachTurnDto coachDto;
        if (apiKey == null)
        {
            var errTurn = new CommunicationTurn
            {
                SessionId = session.Id,
                Role = "coach",
                OriginalText = "Live AI coaching feedback is not configured on this server yet. Please ask the administrator to configure Gemini:ApiKey (or GEMINI_API_KEY). Note: your practice text and word count were still saved honestly.",
                FluencyNote = $"Measured: {wordCount} words • Input: {(request.WasVoiceInput ? "Browser speech-to-text" : "Text")}. (No audio waveform was analyzed.)",
                IsError = true
            };
            _db.CommunicationTurns.Add(errTurn);
            await _db.SaveChangesAsync(ct);
            coachDto = MapTurn(errTurn);
        }
        else
        {
            var parsed = await EvaluateWithGeminiAsync(apiKey, session, session.Turns.TakeLast(10).ToList(), cleanText, request.WasVoiceInput, ct);
            var coachTurn = new CommunicationTurn
            {
                SessionId = session.Id,
                Role = "coach",
                OriginalText = parsed.AiReply,
                CorrectedText = parsed.CorrectedText,
                HasCorrection = parsed.HasCorrection,
                MistakeExplanation = parsed.MistakeExplanation,
                VocabularyTipsJson = JsonSerializer.Serialize(parsed.VocabularyTips ?? new List<string>()),
                PracticeExamplesJson = JsonSerializer.Serialize(parsed.PracticeExamples ?? new List<string>()),
                PronunciationTip = parsed.PronunciationTip,
                FluencyNote = $"Measured: {wordCount} words • Input: {(request.WasVoiceInput ? "Speech-to-Text" : "Typed Text")}. {parsed.FluencyNote}",
                NextExercise = parsed.NextExercise,
                GrammarEstimate = parsed.GrammarEstimate,
                WordCount = CountWords(parsed.AiReply),
                IsError = parsed.IsError
            };
            _db.CommunicationTurns.Add(coachTurn);

            if (parsed.GrammarEstimate.HasValue)
            {
                var priorCount = session.Turns.Count(t => t.Role == "coach" && t.GrammarEstimate.HasValue);
                session.GrammarEstimateAvg = Math.Round(((session.GrammarEstimateAvg * priorCount) + parsed.GrammarEstimate.Value) / (priorCount + 1), 1);
            }
            session.VocabularyCount += (parsed.VocabularyTips?.Count ?? 0);
            await _db.SaveChangesAsync(ct);
            coachDto = MapTurn(coachTurn);
        }

        return new SendCoachTurnResponse(MapSession(session), MapTurn(userTurn), coachDto, used + 1, limit);
    }

    public async Task<CoachSessionDto> CompleteSessionAsync(Guid userId, Guid sessionId, CompleteCoachSessionRequest request, CancellationToken ct = default)
    {
        var session = await _db.CommunicationSessions
            .Include(s => s.Turns)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);

        if (session == null) throw new KeyNotFoundException("Practice session not found.");

        session.Status = "Completed";
        if (request.DurationSeconds > session.DurationSeconds)
            session.DurationSeconds = request.DurationSeconds;
        session.CompletedAt = DateTime.UtcNow;

        var totalWords = session.Turns.Where(t => t.Role == "user").Sum(t => t.WordCount);
        var corrections = session.Turns.Count(t => t.Role == "coach" && t.HasCorrection);
        session.FeedbackSummary = session.TurnsCount == 0
            ? "Session completed before any practice response was recorded."
            : $"Completed {session.TurnsCount} practice turn(s), {totalWords} words total, {corrections} grammar improvement(s), and {session.VocabularyCount} vocabulary tip(s). Estimated grammar score: {session.GrammarEstimateAvg:F0}% (AI estimate, not a certified exam score).";

        await _db.SaveChangesAsync(ct);
        return MapSession(session);
    }

    public async Task DeleteSessionAsync(Guid userId, Guid sessionId)
    {
        var session = await _db.CommunicationSessions
            .Include(s => s.Turns)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session == null) throw new KeyNotFoundException("Practice session not found.");

        var now = DateTime.UtcNow;
        session.IsDeleted = true;
        session.DeletedAt = now;
        foreach (var t in session.Turns)
        {
            t.IsDeleted = true;
            t.DeletedAt = now;
        }
        await _db.SaveChangesAsync();
    }

    public async Task<CoachProgressDashboardDto> GetProgressAsync(Guid userId)
    {
        var sessions = await _db.CommunicationSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        var totalWords = await _db.CommunicationTurns
            .AsNoTracking()
            .Where(t => t.Role == "user" && t.Session.UserId == userId)
            .SumAsync(t => t.WordCount);

        var scored = sessions.Where(s => s.GrammarEstimateAvg > 0).ToList();
        var avgGrammar = scored.Count == 0 ? 0 : Math.Round(scored.Average(s => s.GrammarEstimateAvg), 1);

        var profile = await _db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

        var days = Enumerable.Range(0, 7).Select(i => DateTime.UtcNow.Date.AddDays(-6 + i)).ToList();
        var weekly = days.Select(d =>
        {
            var daySessions = sessions.Where(s => s.CreatedAt.Date == d).ToList();
            var mins = (int)Math.Round(daySessions.Sum(s => s.DurationSeconds) / 60.0);
            return new WeeklyActivityPointDto(d.ToString("ddd"), mins, daySessions.Count);
        }).ToList();

        return new CoachProgressDashboardDto(
            TotalSessions: sessions.Count,
            CompletedSessions: sessions.Count(s => s.Status == "Completed"),
            TotalSpeakingSeconds: sessions.Sum(s => s.DurationSeconds),
            TotalWordsSpoken: totalWords,
            VocabularyLearned: sessions.Sum(s => s.VocabularyCount),
            AvgGrammarEstimate: avgGrammar,
            SpeakingStreak: profile?.LearningStreak ?? 1,
            DailyUsed: await GetTodayUsageAsync(userId),
            DailyLimit: GetDailyLimit(),
            RecentSessions: sessions.Take(12).Select(MapSession).ToList(),
            WeeklyPractice: weekly
        );
    }

    private sealed record GeminiCoachResult(
        string AiReply,
        string? CorrectedText,
        bool HasCorrection,
        string? MistakeExplanation,
        List<string>? VocabularyTips,
        List<string>? PracticeExamples,
        string? PronunciationTip,
        string? FluencyNote,
        string? NextExercise,
        double? GrammarEstimate,
        bool IsError = false
    );

    private async Task<GeminiCoachResult> EvaluateWithGeminiAsync(
        string apiKey, CommunicationSession session, List<CommunicationTurn> history, string userText, bool wasVoice, CancellationToken ct)
    {
        var langRule = session.Language switch
        {
            "hi" => "Explain grammar mistakes and difficult sounds in simple Hindi (Devanagari). Keep practice sentences and corrected English lines in natural English.",
            "en" => "Respond in clear, encouraging English suitable for the user's level. If they write in Hindi, understand them and reply gently in simple English with brief help.",
            _ => "Use warm, simple Hinglish (easy Hindi in English letters + natural English) to explain mistakes, while keeping corrected sentences and practice examples in clear English."
        };

        var historyText = string.Join("\n", history.Select(h => $"{(h.Role == "user" ? "Student" : "Coach")}: {h.OriginalText}"));

        var prompt = $@"You are QYNTRA AI Communication Coach — a friendly, patient, encouraging personal English speaking teacher.
Mode: {session.Mode}
Topic: {session.Topic}
Student Level: {session.Level}
Input Type: {(wasVoice ? "Browser Speech-to-Text transcript (no raw audio waveform received!)" : "Typed text")}
Language rule: {langRule}

Recent conversation:
{historyText}

Latest student message:
""{userText}""

Important honesty rules:
- NEVER embarrass the student. Correct mistakes kindly and naturally.
- NEVER claim you heard raw audio pronunciation/accent/tone or invent a fake pronunciation score. Only comment on tricky English word pronunciations as helpful text guidance (e.g., phonetic tip).
- Clearly continue the conversation with a natural follow-up question matching the mode & topic.
- For grammar/sentence mistakes, provide 2-3 short practice examples.

Return strict JSON:
{{
  ""aiReply"": ""Friendly response + natural follow-up question"",
  ""correctedText"": ""Corrected natural English version (or null if already natural)"",
  ""hasCorrection"": true or false,
  ""mistakeExplanation"": ""Simple explanation of the mistake (or null)"",
  ""vocabularyTips"": [""word - simple meaning""],
  ""practiceExamples"": [""short natural example 1"", ""short natural example 2""],
  ""pronunciationTip"": ""Helpful syllable/sound tip for a tricky word in their message (text-based guide, not an audio score)"",
  ""fluencyNote"": ""Short encouraging estimate about sentence flow and clarity"",
  ""nextExercise"": ""One tiny 30-second speaking/writing exercise to try next"",
  ""grammarEstimate"": 0 to 100 number (AI estimate of grammar accuracy for this message)
}}";

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{GetModel()}:generateContent?key={apiKey}";
        var payload = new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { temperature = 0.65, responseMimeType = "application/json" }
        };

        try
        {
            var resp = await _http.PostAsJsonAsync(url, payload, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini coach returned {Status}", resp.StatusCode);
                return new GeminiCoachResult("AI coach is temporarily busy. Please try sending that again in a moment.", null, false, null, null, null, null, null, null, null, true);
            }

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var rawJson = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(rawJson))
                return new GeminiCoachResult("I could not generate feedback for that message. Please try rephrasing.", null, false, null, null, null, null, null, null, null, true);

            var parsed = JsonSerializer.Deserialize<GeminiCoachResult>(rawJson, JsonOpts);
            if (parsed == null)
                return new GeminiCoachResult("I could not parse the AI feedback. Please try again.", null, false, null, null, null, null, null, null, null, true);
            return parsed;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini coach call failed");
            return new GeminiCoachResult("Could not reach the AI coach right now (timeout/network issue). Please retry.", null, false, null, null, null, null, null, null, null, true);
        }
    }

    private static string BuildOpeningMessage(string mode, string topic, string level, string lang, string? targetSkills = null)
    {
        var hi = lang == "hi";
        var hasSkills = !string.IsNullOrWhiteSpace(targetSkills);
        var skillsNote = hasSkills ? $" I see you're focusing on {targetSkills!.Trim()}." : "";
        return mode switch
        {
            "pronunciation" => hi
                ? $"नमस्ते! आज हम {topic} के लिए English Pronunciation का अभ्यास करेंगे ({level})।{skillsNote} नीचे कोई भी English शब्द या वाक्य बोलें/लिखें — मैं उसे आसान हिंदी में बोलना सिखाऊंगा!"
                : $"Welcome! Today we'll practice English pronunciation for {topic} ({level}).{skillsNote} Speak or type any tricky English word or sentence, and I'll guide you step by step!",
            "grammar" => hi
                ? $"चलिए {topic} पर Grammar सुधारते हैं ({level})!{skillsNote} कोई भी English वाक्य लिखें या बोलें — मैं गलती को आसान हिंदी में समझाऊंगा और 2–3 examples दूंगा।"
                : $"Let's sharpen your English grammar on {topic} ({level}).{skillsNote} Speak or type any sentence—don't worry about mistakes! I'll correct it, explain why, and give 2–3 examples.",
            "confidence" => hi
                ? $"Confidence Builder में आपका स्वागत है! विषय: {topic}।{skillsNote} ऊपर से 30s, 1 min, या 2 min timer चुनें और बिना रुके अपने विचार English में बोलें। तैयार हैं?"
                : $"Welcome to Confidence Builder! Your topic is {topic}.{skillsNote} Pick the 30s, 1m, or 2m timer above and speak freely in English without worrying about perfection. Ready? Tell me about your goals!",
            "interview" => hi
                ? $"Interview Practice शुरू करते हैं ({topic}, {level})!{skillsNote} पहला सवाल: कृपया अपना परिचय English में दीजिए और अपने मुख्य skills या projects के बारे में बताइए।"
                : $"Let's begin your {topic} interview practice ({level}).{skillsNote} Question 1: Please introduce yourself in English and tell me about the skills or projects on your resume that you're most proud of!",
            "public_speaking" => hi
                ? $"Public Speaking Practice में आपका स्वागत है! आपका विषय: {topic}।{skillsNote} 3–5 वाक्यों में अपनी opening, main point, और conclusion English में बोलें या लिखें।"
                : $"Welcome to Public Speaking Practice! Topic: {topic}.{skillsNote} Give a short English talk with an opening hook, 1–2 clear points, and a strong closing line. Start whenever you're ready!",
            "voice" => hi
                ? $"Voice Speaking Practice ({topic})!{skillsNote} Mic बटन दबाएं और English में 2–3 वाक्य बोलें। मैं आपको friendly corrections और tips दूंगा।"
                : $"Ready for Voice Speaking Practice on {topic} ({level})?{skillsNote} Tap the Mic button and speak 2–3 sentences in English about your background, skills, or what you're currently learning!",
            _ => hi
                ? $"नमस्ते! आज हम {topic} पर Daily English Conversation करेंगे ({level})।{skillsNote} शुरुआत करें: आप अपने बारे में, अपने skills, या अपने दिन के बारे में 2–3 वाक्य English में बताइए!"
                : hasSkills
                    ? $"Hello! Let's have a natural English conversation about {topic} ({level}). I noticed your focus on {targetSkills!.Trim()}. To get started, tell me in English how you're learning or using these skills, and what project or goal excites you most!"
                    : $"Hello! Let's have a friendly English conversation about {topic} ({level}). To start, introduce yourself in 2–3 English sentences—tell me about your skills, your resume or studies, and what career goal you're working toward!"
        };
    }

    private static string NormalizeMode(string? m) => !string.IsNullOrWhiteSpace(m) && ValidModes.Contains(m.Trim()) ? m.Trim().ToLowerInvariant() : "conversation";
    private static string NormalizeLevel(string? l) => !string.IsNullOrWhiteSpace(l) && ValidLevels.Contains(l.Trim()) ? l.Trim().ToLowerInvariant() : "beginner";
    private static string NormalizeLanguage(string? l) => !string.IsNullOrWhiteSpace(l) && ValidLanguages.Contains(l.Trim()) ? l.Trim().ToLowerInvariant() : "hinglish";
    private static int CountWords(string? text) => string.IsNullOrWhiteSpace(text) ? 0 : text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;

    private static List<string> ParseList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); } catch { return new(); }
    }

    private static CoachSessionDto MapSession(CommunicationSession s) =>
        new(s.Id, s.Mode, s.Topic, s.Level, s.Language, s.Status, s.DurationSeconds, s.TurnsCount, s.VocabularyCount, s.GrammarEstimateAvg, s.FeedbackSummary, s.CreatedAt, s.CompletedAt);

    private static CoachTurnDto MapTurn(CommunicationTurn t) =>
        new(t.Id, t.SessionId, t.Role, t.OriginalText, t.CorrectedText, t.HasCorrection, t.MistakeExplanation, ParseList(t.VocabularyTipsJson), ParseList(t.PracticeExamplesJson), t.PronunciationTip, t.FluencyNote, t.NextExercise, t.GrammarEstimate, t.WasVoiceInput, t.WordCount, t.IsError, t.CreatedAt);
}
