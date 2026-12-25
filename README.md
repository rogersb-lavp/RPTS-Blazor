# RPTS — Research Project Tracking System (Blazor)

The Kentucky Transportation Center's research project tracker, rebuilt on **ASP.NET Core 10 Blazor**.
It replaces the ASP.NET MVC 5 app in [`rogersb-lavp/RPTS`](https://github.com/rogersb-lavp/RPTS) and works on the **same SQL Server database, unchanged**: same tables, same columns, same AspNet Identity accounts. Both apps can run side by side while people try the new one.

## What's new

| Area | MVC 5 app | This app |
| --- | --- | --- |
| Home | A column of buttons | Dashboard: quarterly-report status sign, budget and progress totals, projects that need attention, what's due in the next 60 days, health of the portfolio, budget by program area |
| Projects list | One long table with text links; Delete next to Edit | Search, status tabs with counts, PI / SAC chair / type / health filters, sortable columns, card view, CSV export, test projects hidden by default |
| Project page | Long page of mostly empty labels | Tabs (overview, schedule, budget, quarterly report, revisions and implementation, comments, documents); progress dials; Gantt timeline with milestones and a "today" line; warnings for past end date, effort not adding to 100%, and missing quarterly report |
| Editing | One very long form | Sectioned editor; repeating data (tasks, fiscal years, milestones, revisions, comments, documents…) as rows you add, remove and reorder; live effort total; validation that points to the problem; warning before leaving with unsaved changes |
| Reports | One button for the Excel file | Quarter picker, who has and hasn't reported, one-click reminder email to PIs who haven't, in-browser preview of the executive summary, the Excel download, and the Word quarterly report and work plan |
| People | Separate admin pages | Search and role filter, project counts, edit in place, access level (User / SuperUser / Admin) and optional password for non-UK accounts |
| Sign-in | Two separate login pages | One page: LinkBlue or RPTS account; optional "Sign in with your UK Microsoft account" |
| Look | Bootstrap 3 | Highway-sign visual language (asphalt, sign green, retroreflective amber, Overpass type), light and dark themes, works on phones, keyboard project search (Ctrl K) |

Progress is calculated the same way as the MVC Executive Summary:
work done = Σ (task share of effort × task % complete); funds used = expended ÷ budgeted; time used = time since start ÷ scheduled duration.

## Solution layout

The solution is a **Tracker Kit** (the shared shell, look and components) plus apps built on it. RPTS is one app; the Design Tracker is another. Each app is published on its own, with its own address and data.

```
RPTS.slnx
src/
  Tracker.Kit/          Shared by every app: sidebar and top bar (KitLayout), Ctrl K search box, light/dark theme,
                        kit.css look, icons, dials, progress bar, timeline, dialogs, toasts, simple cookie sign-in
  RPTS.Core/            RPTS entities (same columns as the live tables), progress metrics, executive-summary math, demo data
  RPTS.Infrastructure/  SQL Server (EF Core), LinkBlue directory sign-in, Word and Excel report generators
    Reports/Legacy/     The MVC report code (QPR from 3901.docx, work plan from Generate4work.docx), ported intact
  RPTS.Web/             RPTS app: pages, sign-in, file downloads; its name and menu are set in Program.cs
    Templates/          3901.docx and Generate4work.docx (same files as the MVC app; do not edit casually)
  Designs.Core/         Design Tracker data and rules: designs, parts library, BOM, releases and BOM compare, file vault records
  Designs.Infrastructure/  Design Tracker storage: EF Core (SQLite file or SQL Server) and a folder for file bytes
  Designs.Web/          Design Tracker app (DTS): dashboard, designs, parts library, suppliers, file downloads
```

### How an app plugs into the kit

In the app's `Program.cs`:

```csharp
builder.Services.AddTrackerKit(o =>
{
    o.AppName = "DTS";
    o.Subtitle = ["Design", "Tracking System"];
    o.Nav = [ new("/", "dashboard", "Dashboard", ExactMatch: true), new("/designs", "chip", "Designs") ];
    o.SearchLabel = "Find a design or part";
});
builder.Services.AddScoped<ISearchProvider, DesignSearch>();   // what Ctrl K finds
```

`Routes.razor` uses `DefaultLayout="typeof(KitLayout)"`, and `App.razor` links `_content/Tracker.Kit/kit.css` and `kit.js`. A new tracker (inspections, grants, …) is a new `X.Core` + `X.Web` pair that does the same.

## Run it in Visual Studio

1. Open `RPTS.slnx` in Visual Studio 2026 (needed for .NET 10).
2. Set **RPTS.Web** as the startup project and press F5.
3. It starts in **demo mode** with invented projects. Sign in as `admin` or `pi`, password `demo`.

### Run the Design Tracker

Set **Designs.Web** as the startup project and press F5 (or run both: right-click the solution → Configure Startup Projects → Multiple). Sign in as `admin`, password `demo`.

The first run creates a SQLite database and fills it with invented demo designs, parts and suppliers. Everything you change is saved there.

| Setting (`appsettings.json`, section `Designs`) | Default | Meaning |
| --- | --- | --- |
| `Database` | `Sqlite` | `Sqlite` (one file) or `SqlServer` |
| `ConnectionString` | `designs.db` in the data folder | Required for `SqlServer` |
| `DataFolder` | `App_Data` (development), `/home/data` (production) | Where the SQLite file and the uploaded files are kept. On Azure App Service, `/home` survives restarts and redeploys. |
| `SeedDemo` | `true` | Fill an empty database with the demo. Set `false` for real use, and delete `designs.db` and the `blobs` folder to start clean. |
| `GitHubToken` | (none) | Lets software projects read private repos and commit `DTS-PROJECT.md`. A fine-grained token with Contents read/write on those repos. Keep it in user secrets or the server's settings, not in the repo. |
| `KicadCli` | found automatically | Path to `kicad-cli.exe` if KiCad isn't in the usual place. |
| `KicadToken` | made on first use | The key KiCad sends when it reads the parts library. |
| `Printers` | (none) | Networked 3D printers to send G-code to: a list of `{ "Name", "Type", "Url", "ApiKey" }`. `Type` is `OctoPrint`, `Moonraker` (Klipper: Mainsail/Fluidd) or `PrusaLink`. The server must be able to reach the printer's address. |

Example printer setting:

```json
"Printers": [ { "Name": "Bench Prusa", "Type": "PrusaLink", "Url": "http://192.168.1.50", "ApiKey": "…" } ]
```

**What it does**

- **Parts library.** Each part has a number (P-0001…), description, category, lifecycle, cost, lead time, and its approved manufacturer parts (the AML) with one preferred. BOM lines point to library parts, so marking a part obsolete flags every design that uses it. Each part page shows where it is used, in work and in releases. A free-text BOM line can be added to the library with one click.
- **Releases.** A design's `Revision` is the revision in work. Releasing it freezes a snapshot (every BOM value, the requirements, and the exact version of each of that revision's files) and moves the design to the next letter. The first release needs no change request; later ones need a change request to that revision marked Approved, which becomes Released. Released revisions and their files can't be edited.
- **Compare BOMs** between any two revisions (released or in work): added, removed and changed lines, with what changed.
- **File vault.** Upload files per revision, check out to lock, check in a new version with a comment, download any version. Files of a released revision are locked.
- **Viewer.** Click a file to see it on the right: Gerbers (a layer, or a zip as the whole board, top or bottom), PNG/JPG, SVG, PDF, text and CSV, and STL/3MF/OBJ in 3D. The scripts are built from `tools/viewer` (`npm install`, `npm run build`).
- **Three kinds of project.** Hardware designs (boards, modules, cables, devices, with their firmware), **Software** projects (toolchain, language, what it builds into, where it runs, its GitHub repo with live commits and releases) and **3D parts** (CAD tool, material, printer and slicer settings, 3D view, send G-code to a printer).
- **Parameters and checks.** Name a design's numbers (values with SI prefixes, or `=formulas`) in the requirements workspace; a requirement checked against one passes or fails on its own as values change.
- **KiCad.** On a hardware design's Files tab, point it at the KiCad project folder and press Sync: it runs `kicad-cli` (KiCad 7 or newer, found under Program Files or set with `Designs:KicadCli`) to make the schematic PDF, BOM, Gerbers and drill (zip), pick-and-place, a STEP model and a zip of the project, puts them in the vault as new versions, and opens the BOM changes for review. The other way round, the Parts library page gives a `.kicad_httplib` file so KiCad 8+ reads the parts library straight from the tracker (symbol, footprint, value, P-number, MPN). Its key is `Designs:KicadToken`, or one made and kept in the data folder.
- **Testing.** Software projects import test results (JUnit XML from GoogleTest, pytest and most CI tools; Visual Studio .trx) and coverage (Cobertura from gcovr or coverlet). Tests are tied to requirements by the ID in their name or by hand, and marked as robustness tests by name or by hand. GitHub Actions runs show on the Software tab.
- **Safety standards.** A software project can be built to DO-178C (or DO-278A, IEC 62304, ISO 26262, IEC 61508, EN 50128) at a level. Its certification tab shows what the level asks, the Annex A objectives the tracker has evidence for, and the trace matrix (system → high-level → low-level → code → normal and robustness tests) with every gap; it exports as CSV. It tracks evidence; it doesn't certify.
- **Ask AI.** Makes a query file (the question, the chosen parts of the design, and a strict answer format) to take to any AI; paste or upload the answer and accept its suggested requirements, requirement changes, BOM changes, tasks and notes one by one.

The database is created with EF Core's `EnsureCreated`. Before changing the schema of a database that holds real data, switch to EF Core migrations.

## Use the live database

1. Right-click **RPTS.Web** › **Manage User Secrets**, and add the real connection string (never commit it):

   ```json
   {
     "ConnectionStrings": {
       "Rpts": "Data Source=RPTS\\;Initial Catalog=ResProject_Rogers;User ID=rptsprgm;Password=…;MultipleActiveResultSets=true;TrustServerCertificate=true"
     },
     "Rpts": { "DataMode": "SqlServer" }
   }
   ```

2. Table names are in `appsettings.json` under `Rpts` (`ProjectTable` = `rptsnov8002022`, `UsersTable` = `rptsALLUSERSbakjune2019`). Change them there if the live table changes, as the MVC app's `[Table]` history shows it has before.

Nothing in this app creates or alters tables. There are no EF migrations.

## Sign-in

- **LinkBlue**: checked against UK Active Directory (`Rpts:Ldap`, default `ad.uky.edu`). On Windows the check uses Kerberos/NTLM; on another OS set `UseSsl: true` (LDAPS). The person then needs an RPTS account (AspNetUsers), found by LinkBlue ID or, as the MVC Manage Users page created them, by email.
- **RPTS account** (people outside UK): email and password from AspNetUsers. Existing passwords keep working; new ones are hashed in the Identity 2 format, so the MVC app can still read them.
- **UK Microsoft account** (optional): register an app in Entra ID with redirect URI `https://<site>/signin-oidc`, then set `MicrosoftSignIn:Enabled`, `ClientId` and `ClientSecret` (secret in user secrets or the server's environment).

Roles are unchanged: **Admin** (everything), **SuperUser** (edit every project), **User** (edit projects where their people-list name is PI, Co-PI or 2nd Co-PI). One deliberate change: only Admins can delete a project (the MVC app let every User delete any project).

## Put the Design Tracker online (Azure)

It is its own site, separate from RPTS. Never publish it over the RPTS2 site.

### Sample version, to show the pages and features

1. In Visual Studio, right-click **Designs.Web** › **Publish** › **Azure** › **Azure App Service (Linux)** › **Create new**. Pick a new name and the hosting plan RPTS2 already uses, then **Publish**.
2. Sign in as `boop`, password `goop`.

That's all. It holds only invented data, visitors can't add files, and everything resets when the site restarts. Never put real designs in it.

### Private version, for real designs

Adding the sign-in settings below turns the sample off.

1. On your PC, run **Designs.Web**, sign in, and open `/set-password`. Choose a login and password and keep the three settings it makes. To let someone look and comment, choose **A reviewer** on the same page and make three more for them, with a different login.
2. In Visual Studio, right-click **Designs.Web** › **Publish** › **Azure** › **Azure App Service (Linux)** › **Create new**. Pick a new name and the hosting plan RPTS2 already uses, then **Publish**.
3. In the Azure portal, open the new site › **Settings** › **Environment variables**, add the settings, and **Apply**. The site restarts.
4. Under **Settings** › **Configuration** (General settings), turn on **Web sockets** if it's listed and **HTTPS Only**.

Until step 3 is done the site is the sample version (set `Designs__PublicSample` to `false` to keep it locked instead). The demo sign-in (`admin` / `demo`) works only on a developer's PC. Five wrong tries lock that network address out for 15 minutes. Changing the password signs out every older session.
The private version starts empty. Your local `App_Data` is never published.

**What a reviewer can do.** See every design on that site, open and download its files, and comment on a file or on the whole project. They can't change, add or delete anything, and don't see the BOM, suppliers, notes or other pages. You read their comments on the design's **Comments** tab, where you can answer and mark them done. To try it on your PC, sign in as `reviewer`, password `demo`. New pages go to the owner only unless they are put in `Components/Review`.

## Deploy to the IIS server

1. Install the **ASP.NET Core 10 Hosting Bundle** on the server and enable the IIS **WebSocket Protocol** feature (Blazor Server uses it).
2. Right-click **RPTS.Web** › **Publish** › Folder, and copy the output to the site folder (a new site or application next to the MVC one is the safest way to try it).
3. Put the connection string on the server, not in the repo: an `appsettings.Production.json` next to the app, or the environment variable `ConnectionStrings__Rpts`. Production defaults to `DataMode: SqlServer`.
4. Give the app pool's identity a persistent profile ("Load User Profile" = true) so sign-in cookies survive restarts.

## Building without NuGet access

`dotnet build src/RPTS.Web -p:RptsOffline=true` builds the user interface alone with demo data (no SQL Server, directory or report code). Visual Studio uses the normal build.

## Known differences from the MVC app

- Executive Summary "past completion date" no longer uses the hard-coded 9/30/2016 test date that the MVC code also checked; percentages are written as numbers so Excel's % format applies.
- The work plan Word file is repaired after generation (the MVC code placed whole `<w:body>` elements inside the body, which Word tolerates but other readers show as blank pages).
- Project website "time elapsed" is computed the same way as everywhere else instead of often showing 0%.
