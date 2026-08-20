/* ============================================================================
   Seed mixed reviews for "The Way of Kings" from all current users.

   PART 1 — one BOOK review per user for the book.
   PART 2 — one CHARACTER review per user for EACH character of the book.

   - Idempotent: skips any user who already has a review for that book /
     character (respects the unique (UserId, BookId) and (UserId, CharacterId)
     indexes). Safe to re-run.
   - Mixed sentiment: pools of legit-sounding reviews (ratings 1-5) are cycled
     across users so opinions and ratings stay varied — real fans, lukewarm
     middles, and a few detractors.
   - Character reviews weave the character's actual name into the text.
   - CreatedAt is spread over the last ~4 months.

   Run against the SAME database the API uses.
   ========================================================================== */

SET NOCOUNT ON;

DECLARE @BookId INT = (SELECT TOP 1 Id FROM Books WHERE Title = N'The Way of Kings');

/* ---- Book review pool (rating 1-5) --------------------------------------- */
DECLARE @Reviews TABLE (Idx INT IDENTITY(1,1), Rating INT, Txt NVARCHAR(MAX));
INSERT INTO @Reviews (Rating, Txt) VALUES
(5, N'One of the best epic fantasies I''ve ever read. The world of Roshar feels utterly alive — the highstorms, the spren, the whole ecology. Sanderson plays a long game and it pays off completely.'),
(5, N'Bridge Four. That''s the whole review. Kaladin''s arc from despair back to hope wrecked me and then rebuilt me, and the final hundred pages are the best thing I''ve read in modern fantasy.'),
(4, N'A magnificent, immersive doorstopper. The magic system is precise and satisfying and Dalinar''s visions kept me guessing the entire time. Loses a star only because it asks for real patience early on.'),
(5, N'Sanderson is a master architect. Every payoff is set up chapters in advance, the Radiant powers are incredible, and the ending had me buying the sequel before I''d even closed the book.'),
(2, N'I really wanted to love this but it is bloated. Beautiful ideas buried under endless pages of walking and internal monologue. It could have been half the length and twice as good.'),
(3, N'Mixed feelings. Stunning worldbuilding and a couple of genuinely unforgettable moments, but the pacing drags badly through the middle and Shallan''s chapters lost me every time.'),
(1, N'DNF around page 300. I just could not get invested. Slow, self-serious, and far too long for the amount that actually happens. Not for me.'),
(4, N'Dalinar is the heart of this book for me — a leader wrestling with honor while everyone around him whispers that he''s going mad. The flashbacks to Kaladin''s past are brutal and brilliant.'),
(2, N'Overhyped, at least for me. There are flashes of greatness, but you have to wade through a swamp of filler to reach them. I''m not sure I have the stamina for the rest of the series.'),
(5, N'The "Sanderlanche" is real. The last act detonates every single thread the book had been patiently laying down for 900 pages. Words of Radiance went straight into my cart.'),
(3, N'Gorgeous and ambitious, but exhausting. I admire it more than I actually enjoyed it. Great if you love a slow-burn epic; frustrating if you don''t have the patience for one.'),
(4, N'Deeply immersive. The interludes, the little in-world epigraphs, the sheer density of detail — you can tell every inch of Roshar was designed with care. A big commitment, but worth it.'),
(2, N'The prose is functional at best and the middle third is a slog. The climax is genuinely great, but it is a very, very long walk to get there. Hard to recommend without a warning.'),
(5, N'Life before death, strength before weakness, journey before destination. This book earned that oath. Easily a new favorite — I finished it and immediately wanted to start again.');

/* ---- Character review pool ({name} is replaced with the character''s name) -
   Columns: Overall, Depth, Development, Consistency, Impact, Memorability, Txt
   (all ratings are on a 1-5 scale, halves allowed) ------------------------- */
DECLARE @CharReviews TABLE (
    Idx INT IDENTITY(1,1),
    Overall REAL, Depth REAL, Development REAL, Consistency REAL, Impact REAL, Memorability REAL,
    Txt NVARCHAR(MAX)
);
INSERT INTO @CharReviews (Overall, Depth, Development, Consistency, Impact, Memorability, Txt) VALUES
(5.0, 5, 5, 5, 5, 5, N'{name} is the reason I kept turning pages. Layered, flawed, and impossible to forget — one of the best-written characters I''ve come across in the genre.'),
(5.0, 5, 5, 4.5, 5, 5, N'Every scene with {name} crackles. The growth feels earned, the internal conflict is handled with real care, and the payoff is enormous.'),
(4.0, 4, 4.5, 4, 4, 4, N'{name} carries so much of this story. Not perfect, and a little slow to get going, but by the end I was completely invested.'),
(4.5, 4.5, 4.5, 5, 4.5, 4, N'{name} is wonderfully complex and the motivations stay consistent throughout. Docked half a point only for some repetitive introspection.'),
(2.0, 2, 1.5, 2, 2, 2.5, N'Honestly, {name} didn''t work for me. Lots of page time, not much payoff — the same emotional beats over and over.'),
(3.0, 3, 3, 3.5, 3, 3, N'{name} is fine. There are strong moments, but the character can feel more like a vehicle for the plot than a real person.'),
(1.0, 1.5, 1, 1, 1.5, 1, N'I could not connect with {name} at all. Flat, and the decisions never once felt believable to me.'),
(5.0, 5, 5, 4.5, 5, 5, N'{name} broke my heart and then put it back together. Memorable, believable, and central to everything I loved about this book.'),
(2.5, 3, 2.5, 2.5, 3, 2.5, N'Mixed on {name}. Great concept, uneven execution — some chapters shine and others drag badly.'),
(4.0, 4, 4, 4.5, 3.5, 4, N'{name} really grew on me. The consistency is impressive and there''s a quiet depth that rewards patience.'),
(3.5, 3.5, 3, 4, 3.5, 4, N'Solid. {name} has genuine presence and a couple of standout moments, even if the development stalls through the middle.'),
(1.5, 2, 1.5, 2, 1.5, 1.5, N'Underwhelmed by {name}. The potential is obvious but it never comes together, and the impact on the story felt minimal.');

IF @BookId IS NULL
BEGIN
    PRINT 'Book "The Way of Kings" was not found in Books.Title — nothing inserted. Check the exact title/spelling.';
END
ELSE
BEGIN
    DECLARE @Count    INT = (SELECT COUNT(*) FROM @Reviews);
    DECLARE @CharPool INT = (SELECT COUNT(*) FROM @CharReviews);

    BEGIN TRAN;

    /* ---- PART 1: book reviews ------------------------------------------- */
    ;WITH RankedUsers AS (
        SELECT UserId, ROW_NUMBER() OVER (ORDER BY UserId) AS rn
        FROM Users
    )
    INSERT INTO BookReviews (BookId, UserId, Rating, ReviewText, CreatedAt)
    SELECT
        @BookId,
        u.UserId,
        r.Rating,
        r.Txt,
        DATEADD(DAY, -((u.rn * 7) % 120), SYSUTCDATETIME())
    FROM RankedUsers u
    JOIN @Reviews r ON r.Idx = ((u.rn - 1) % @Count) + 1
    WHERE NOT EXISTS (
        SELECT 1 FROM BookReviews br
        WHERE br.BookId = @BookId AND br.UserId = u.UserId
    );

    PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' book review(s) inserted for "The Way of Kings".';

    /* ---- PART 2: one character review per user, per character ----------- */
    ;WITH RankedUsers AS (
        SELECT UserId, ROW_NUMBER() OVER (ORDER BY UserId) AS urn
        FROM Users
    ),
    RankedChars AS (
        SELECT CharacterId, Name, ROW_NUMBER() OVER (ORDER BY CharacterId) AS crn
        FROM Characters
        WHERE BookId = @BookId
    )
    INSERT INTO CharacterReviews
        (CharacterId, UserId, OverallRating, DepthComplexity, CharacterDevelopment,
         ConsistencyBelievability, ImpactOnStory, Memorability, ReviewText, CreatedAt)
    SELECT
        c.CharacterId,
        u.UserId,
        cr.Overall,
        cr.Depth,
        cr.Development,
        cr.Consistency,
        cr.Impact,
        cr.Memorability,
        REPLACE(cr.Txt, N'{name}', c.Name),
        DATEADD(DAY, -(((u.urn * 5) + (c.crn * 3)) % 120), SYSUTCDATETIME())
    FROM RankedUsers u
    CROSS JOIN RankedChars c
    JOIN @CharReviews cr ON cr.Idx = (((u.urn - 1) + (c.crn - 1)) % @CharPool) + 1
    WHERE NOT EXISTS (
        SELECT 1 FROM CharacterReviews xr
        WHERE xr.CharacterId = c.CharacterId AND xr.UserId = u.UserId
    );

    PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' character review(s) inserted across the book''s characters.';

    COMMIT TRAN;
END
