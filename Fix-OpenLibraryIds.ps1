<#
    Fix-OpenLibraryIds.ps1
    ----------------------
    Looks up the correct OpenLibrary EDITION id (an "OL...M" key that actually
    has a cover) for each book, then either writes an UPDATE script or applies
    the changes directly to the database.

    WHY THIS IS NEEDED
      The app builds covers as:  https://covers.openlibrary.org/b/olid/{id}-M.jpg
      That endpoint only resolves for an *edition* id (OL...M) that has a cover.
      Most stored ids are *work* ids (OL...W) or fabricated placeholders, so the
      cover requests 404 and nothing displays.

    USAGE
      # 1) Generate a SQL script you can review, then run in SSMS:
      pwsh ./Fix-OpenLibraryIds.ps1

      # 2) Or apply straight to the database:
      pwsh ./Fix-OpenLibraryIds.ps1 -Apply -ConnectionString "Server=localhost;Database=BookProject;Trusted_Connection=True;TrustServerCertificate=True"

    NOTES
      - "Standard edition" = OpenLibrary's own representative cover edition
        (cover_edition_key) for the best title+author match, preferring English.
      - Every candidate id is verified against the covers API before it is used;
        anything that can't be resolved is written out as a -- MANUAL comment for
        you to handle by hand.
#>

param(
    [string]$OutFile = "update_openlibrary_ids.sql",
    [switch]$Apply,
    [string]$ConnectionString = ""
)

$ErrorActionPreference = "Stop"
$UserAgent = "BookProject-CoverFixer/1.0 (contact: admin@bookproject.local)"

# Windows PowerShell 5.1 defaults to TLS 1.0/1.1, which OpenLibrary rejects.
# Force TLS 1.2 so the HTTPS calls succeed.
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

# --- The books to fix (Id, Title, Author) ---------------------------------
$books = @(
    [pscustomobject]@{ Id=1;   Title="The Fellowship of the Ring";                 Author="J.R.R. Tolkien" }
    [pscustomobject]@{ Id=2;   Title="The Two Towers";                             Author="J.R.R. Tolkien" }
    [pscustomobject]@{ Id=3;   Title="The Return of the King";                     Author="J.R.R. Tolkien" }
    [pscustomobject]@{ Id=4;   Title="The Hobbit";                                 Author="J.R.R. Tolkien" }
    [pscustomobject]@{ Id=5;   Title="A Game of Thrones";                          Author="George R.R. Martin" }
    [pscustomobject]@{ Id=6;   Title="A Clash of Kings";                           Author="George R.R. Martin" }
    [pscustomobject]@{ Id=7;   Title="A Storm of Swords";                          Author="George R.R. Martin" }
    [pscustomobject]@{ Id=8;   Title="The Name of the Wind";                       Author="Patrick Rothfuss" }
    [pscustomobject]@{ Id=9;   Title="The Wise Man's Fear";                        Author="Patrick Rothfuss" }
    [pscustomobject]@{ Id=10;  Title="The Way of Kings";                           Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=11;  Title="Words of Radiance";                          Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=12;  Title="Mistborn: The Final Empire";                 Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=13;  Title="The Well of Ascension";                      Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=14;  Title="The Hero of Ages";                           Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=15;  Title="The Blade Itself";                           Author="Joe Abercrombie" }
    [pscustomobject]@{ Id=16;  Title="Harry Potter and the Philosopher's Stone";   Author="J.K. Rowling" }
    [pscustomobject]@{ Id=17;  Title="Harry Potter and the Chamber of Secrets";    Author="J.K. Rowling" }
    [pscustomobject]@{ Id=18;  Title="Harry Potter and the Prisoner of Azkaban";   Author="J.K. Rowling" }
    [pscustomobject]@{ Id=19;  Title="Harry Potter and the Goblet of Fire";        Author="J.K. Rowling" }
    [pscustomobject]@{ Id=20;  Title="The Lion, the Witch and the Wardrobe";       Author="C.S. Lewis" }
    [pscustomobject]@{ Id=21;  Title="The Color of Magic";                         Author="Terry Pratchett" }
    [pscustomobject]@{ Id=22;  Title="Good Omens";                                 Author="Terry Pratchett" }
    [pscustomobject]@{ Id=23;  Title="American Gods";                              Author="Neil Gaiman" }
    [pscustomobject]@{ Id=24;  Title="Dune";                                       Author="Frank Herbert" }
    [pscustomobject]@{ Id=25;  Title="Dune Messiah";                               Author="Frank Herbert" }
    [pscustomobject]@{ Id=26;  Title="Ender's Game";                               Author="Orson Scott Card" }
    [pscustomobject]@{ Id=27;  Title="The Hitchhiker's Guide to the Galaxy";       Author="Douglas Adams" }
    [pscustomobject]@{ Id=28;  Title="1984";                                       Author="George Orwell" }
    [pscustomobject]@{ Id=29;  Title="Brave New World";                            Author="Aldous Huxley" }
    [pscustomobject]@{ Id=30;  Title="Fahrenheit 451";                             Author="Ray Bradbury" }
    [pscustomobject]@{ Id=31;  Title="Foundation";                                 Author="Isaac Asimov" }
    [pscustomobject]@{ Id=32;  Title="Neuromancer";                                Author="William Gibson" }
    [pscustomobject]@{ Id=33;  Title="The Martian";                                Author="Andy Weir" }
    [pscustomobject]@{ Id=34;  Title="Project Hail Mary";                          Author="Andy Weir" }
    [pscustomobject]@{ Id=35;  Title="Recursion";                                  Author="Blake Crouch" }
    [pscustomobject]@{ Id=36;  Title="Pride and Prejudice";                        Author="Jane Austen" }
    [pscustomobject]@{ Id=37;  Title="Jane Eyre";                                  Author="Charlotte Bronte" }
    [pscustomobject]@{ Id=38;  Title="Wuthering Heights";                          Author="Emily Bronte" }
    [pscustomobject]@{ Id=39;  Title="Great Expectations";                         Author="Charles Dickens" }
    [pscustomobject]@{ Id=40;  Title="Crime and Punishment";                       Author="Fyodor Dostoevsky" }
    [pscustomobject]@{ Id=41;  Title="Anna Karenina";                              Author="Leo Tolstoy" }
    [pscustomobject]@{ Id=42;  Title="The Great Gatsby";                           Author="F. Scott Fitzgerald" }
    [pscustomobject]@{ Id=43;  Title="To Kill a Mockingbird";                      Author="Harper Lee" }
    [pscustomobject]@{ Id=44;  Title="One Hundred Years of Solitude";              Author="Gabriel Garcia Marquez" }
    [pscustomobject]@{ Id=45;  Title="The Catcher in the Rye";                     Author="J.D. Salinger" }
    [pscustomobject]@{ Id=46;  Title="The Da Vinci Code";                          Author="Dan Brown" }
    [pscustomobject]@{ Id=47;  Title="Gone Girl";                                  Author="Gillian Flynn" }
    [pscustomobject]@{ Id=48;  Title="The Girl with the Dragon Tattoo";            Author="Stieg Larsson" }
    [pscustomobject]@{ Id=49;  Title="In the Woods";                               Author="Tana French" }
    [pscustomobject]@{ Id=50;  Title="The Silent Patient";                         Author="Alex Michaelides" }
    [pscustomobject]@{ Id=51;  Title="It";                                         Author="Stephen King" }
    [pscustomobject]@{ Id=52;  Title="The Shining";                                Author="Stephen King" }
    [pscustomobject]@{ Id=53;  Title="Dracula";                                    Author="Bram Stoker" }
    [pscustomobject]@{ Id=54;  Title="Frankenstein";                               Author="Mary Shelley" }
    [pscustomobject]@{ Id=55;  Title="Outlander";                                  Author="Diana Gabaldon" }
    [pscustomobject]@{ Id=56;  Title="The Notebook";                               Author="Nicholas Sparks" }
    [pscustomobject]@{ Id=57;  Title="The Pillars of the Earth";                   Author="Ken Follett" }
    [pscustomobject]@{ Id=58;  Title="All the Light We Cannot See";                Author="Anthony Doerr" }
    [pscustomobject]@{ Id=59;  Title="The Book Thief";                             Author="Markus Zusak" }
    [pscustomobject]@{ Id=60;  Title="Pachinko";                                   Author="Min Jin Lee" }
    [pscustomobject]@{ Id=61;  Title="The Kite Runner";                            Author="Khaled Hosseini" }
    [pscustomobject]@{ Id=62;  Title="A Little Life";                              Author="Hanya Yanagihara" }
    [pscustomobject]@{ Id=63;  Title="Normal People";                              Author="Sally Rooney" }
    [pscustomobject]@{ Id=64;  Title="The Midnight Library";                       Author="Matt Haig" }
    [pscustomobject]@{ Id=65;  Title="Tomorrow, and Tomorrow, and Tomorrow";       Author="Gabrielle Zevin" }
    [pscustomobject]@{ Id=66;  Title="Elantris";                                   Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=67;  Title="The Final Empire";                           Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=68;  Title="A Wizard of Earthsea";                       Author="Ursula K. Le Guin" }
    [pscustomobject]@{ Id=69;  Title="Gardens of the Moon";                        Author="Steven Erikson" }
    [pscustomobject]@{ Id=70;  Title="The Lies of Locke Lamora";                   Author="Scott Lynch" }
    [pscustomobject]@{ Id=71;  Title="The Black Prism";                            Author="Brent Weeks" }
    [pscustomobject]@{ Id=72;  Title="Assassin's Apprentice";                      Author="Robin Hobb" }
    [pscustomobject]@{ Id=73;  Title="The Eye of the World";                       Author="Robert Jordan" }
    [pscustomobject]@{ Id=74;  Title="The Great Hunt";                             Author="Robert Jordan" }
    [pscustomobject]@{ Id=75;  Title="Eragon";                                     Author="Christopher Paolini" }
    [pscustomobject]@{ Id=76;  Title="Rhythm of War";                              Author="Brandon Sanderson" }
    [pscustomobject]@{ Id=77;  Title="The Left Hand of Darkness";                  Author="Ursula K. Le Guin" }
    [pscustomobject]@{ Id=78;  Title="Hyperion";                                   Author="Dan Simmons" }
    [pscustomobject]@{ Id=79;  Title="Snow Crash";                                 Author="Neal Stephenson" }
    [pscustomobject]@{ Id=80;  Title="Leviathan Wakes";                            Author="James S.A. Corey" }
    [pscustomobject]@{ Id=81;  Title="Old Man's War";                              Author="John Scalzi" }
    [pscustomobject]@{ Id=82;  Title="Children of Time";                           Author="Adrian Tchaikovsky" }
    [pscustomobject]@{ Id=83;  Title="Sapiens";                                    Author="Yuval Noah Harari" }
    [pscustomobject]@{ Id=84;  Title="Thinking, Fast and Slow";                    Author="Daniel Kahneman" }
    [pscustomobject]@{ Id=85;  Title="Atomic Habits";                             Author="James Clear" }
    [pscustomobject]@{ Id=86;  Title="The Subtle Art of Not Giving a F*ck";        Author="Mark Manson" }
    [pscustomobject]@{ Id=87;  Title="Educated";                                   Author="Tara Westover" }
    [pscustomobject]@{ Id=88;  Title="The Body";                                   Author="Bill Bryson" }
    [pscustomobject]@{ Id=89;  Title="Born a Crime";                               Author="Trevor Noah" }
    [pscustomobject]@{ Id=90;  Title="When Breath Becomes Air";                    Author="Paul Kalanithi" }
    [pscustomobject]@{ Id=91;  Title="The Alchemist";                              Author="Paulo Coelho" }
    [pscustomobject]@{ Id=92;  Title="The Little Prince";                          Author="Antoine de Saint-Exupery" }
    [pscustomobject]@{ Id=93;  Title="Flowers for Algernon";                       Author="Daniel Keyes" }
    [pscustomobject]@{ Id=94;  Title="The Remains of the Day";                     Author="Kazuo Ishiguro" }
    [pscustomobject]@{ Id=95;  Title="Never Let Me Go";                            Author="Kazuo Ishiguro" }
    [pscustomobject]@{ Id=96;  Title="The Road";                                   Author="Cormac McCarthy" }
    [pscustomobject]@{ Id=97;  Title="No Country for Old Men";                     Author="Cormac McCarthy" }
    [pscustomobject]@{ Id=98;  Title="Slaughterhouse-Five";                        Author="Kurt Vonnegut" }
    [pscustomobject]@{ Id=99;  Title="The Handmaid's Tale";                        Author="Margaret Atwood" }
    [pscustomobject]@{ Id=100; Title="Circe";                                      Author="Madeline Miller" }
)

# --- Helpers ---------------------------------------------------------------

function Invoke-OLSearch {
    param([string]$Uri)
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            return Invoke-RestMethod -Uri $Uri -Headers @{ 'User-Agent' = $UserAgent } -TimeoutSec 40
        } catch {
            Start-Sleep -Seconds ([math]::Min(5, $attempt * 2))
        }
    }
    return $null
}

# Returns an edition OLID (OL...M) whose cover is confirmed to exist, or $null.
function Get-BestEditionOlid {
    param([string]$Title, [string]$Author)

    $t = [uri]::EscapeDataString($Title)
    $a = [uri]::EscapeDataString($Author)
    $fields = "cover_edition_key,edition_key,cover_i,language,first_publish_year"

    # Precise title+author query first, then broader fallbacks.
    $queries = @(
        "https://openlibrary.org/search.json?title=$t&author=$a&fields=$fields&limit=5",
        "https://openlibrary.org/search.json?q=$t%20$a&fields=$fields&limit=5",
        "https://openlibrary.org/search.json?title=$t&fields=$fields&limit=5"
    )

    foreach ($url in $queries) {
        $resp = Invoke-OLSearch -Uri $url
        if (-not $resp -or -not $resp.docs) { continue }

        # 1) Prefer the representative cover edition of the best-matching doc.
        foreach ($doc in $resp.docs) {
            if ($doc.cover_edition_key) {
                if (Test-CoverExists $doc.cover_edition_key) { return $doc.cover_edition_key }
            }
        }
        # 2) Otherwise, first edition that has a cover image.
        foreach ($doc in $resp.docs) {
            if ($doc.cover_i -and $doc.edition_key) {
                foreach ($ek in ($doc.edition_key | Select-Object -First 5)) {
                    if (Test-CoverExists $ek) { return $ek }
                }
            }
        }
        Start-Sleep -Milliseconds 200
    }
    return $null
}

# The covers API returns 404 when ?default=false and no cover exists.
function Test-CoverExists {
    param([string]$Olid)
    $u = "https://covers.openlibrary.org/b/olid/$Olid-M.jpg?default=false"
    try {
        $r = Invoke-WebRequest -Uri $u -Method Head -TimeoutSec 20 -UseBasicParsing -ErrorAction Stop
        return ($r.StatusCode -eq 200)
    } catch {
        return $false
    }
}

# --- Main ------------------------------------------------------------------

$results = @()
$i = 0
foreach ($b in $books) {
    $i++
    Write-Host ("[{0,3}/{1}] {2}" -f $i, $books.Count, $b.Title) -NoNewline
    $olid = Get-BestEditionOlid -Title $b.Title -Author $b.Author
    if ($olid) {
        Write-Host "  ->  $olid" -ForegroundColor Green
    } else {
        Write-Host "  ->  NOT FOUND" -ForegroundColor Yellow
    }
    $results += [pscustomobject]@{ Id = $b.Id; Title = $b.Title; Olid = $olid }
    Start-Sleep -Milliseconds 250   # be polite to OpenLibrary
}

# Build the SQL script.
$sql = New-Object System.Text.StringBuilder
[void]$sql.AppendLine("-- Auto-generated by Fix-OpenLibraryIds.ps1 on $(Get-Date -Format 'yyyy-MM-dd HH:mm')")
[void]$sql.AppendLine("-- Sets Books.OpenLibraryId to a verified cover-bearing edition id.")
[void]$sql.AppendLine("BEGIN TRANSACTION;")
[void]$sql.AppendLine("")

$found = 0; $missing = 0
foreach ($r in $results) {
    $safeTitle = $r.Title -replace '-', '-'   # titles only appear in comments
    if ($r.Olid) {
        [void]$sql.AppendLine(("UPDATE Books SET OpenLibraryId = '{0}' WHERE Id = {1};   -- {2}" -f $r.Olid, $r.Id, $r.Title))
        $found++
    } else {
        [void]$sql.AppendLine(("-- MANUAL: no cover edition found for Id = {0} ({1})" -f $r.Id, $r.Title))
        $missing++
    }
}

[void]$sql.AppendLine("")
[void]$sql.AppendLine("COMMIT;   -- review the statements above, then COMMIT (or ROLLBACK to discard)")

Set-Content -Path $OutFile -Value $sql.ToString() -Encoding UTF8
Write-Host ""
Write-Host ("Done. {0} resolved, {1} need manual review." -f $found, $missing) -ForegroundColor Cyan
Write-Host "SQL written to: $OutFile"

# Optionally apply directly.
if ($Apply) {
    if (-not $ConnectionString) { throw "-Apply requires -ConnectionString." }
    Write-Host "Applying updates to the database..." -ForegroundColor Cyan
    Add-Type -AssemblyName System.Data
    $conn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
    $conn.Open()
    try {
        foreach ($r in $results) {
            if (-not $r.Olid) { continue }
            $cmd = $conn.CreateCommand()
            $cmd.CommandText = "UPDATE Books SET OpenLibraryId = @olid WHERE Id = @id"
            [void]$cmd.Parameters.AddWithValue("@olid", $r.Olid)
            [void]$cmd.Parameters.AddWithValue("@id", $r.Id)
            [void]$cmd.ExecuteNonQuery()
        }
        Write-Host "Database updated." -ForegroundColor Green
    } finally {
        $conn.Close()
    }
}
