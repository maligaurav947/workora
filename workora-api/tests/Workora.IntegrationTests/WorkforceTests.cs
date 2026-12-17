using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Workora.Organization.Domain;
using Xunit;

public sealed class LocalPostgresFact : FactAttribute
{
    public LocalPostgresFact()
    {
        if (Environment.GetEnvironmentVariable("WORKORA_TEST_DATABASE") != "local-workforce")
            Skip = "Requires a disposable local PostgreSQL database";
    }
}
public sealed class WorkforceTests
{
    [LocalPostgresFact]
    public async Task EmployeeToPublishedPayslip()
    {
        // Only opt in on a disposable local PostgreSQL database.

        using var app = new WebApplicationFactory<Program>();
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<PlatformDb>();
        var cs = new Npgsql.NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        Assert.Equal("127.0.0.1", cs.Host);
        Assert.StartsWith("wk004test", cs.Database);
        await db.Database.MigrateAsync();
        var users = sp.GetRequiredService<UserManager<Account>>();
        var ticket = sp.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentityConstants.ApplicationScheme);
        var tag = Guid.NewGuid().ToString("N");
        var tenant = Guid.NewGuid(); var company = Guid.NewGuid();
        void Seed(Guid tid, Guid cid, string slug) => db.AddRange(new Tenant { Id = tid, Slug = slug, Active = true }, new Company { Id = cid, TenantId = tid, LegalName = "Synthetic" });
        Seed(tenant, company, tag); await db.SaveChangesAsync();
        async Task<HttpClient> Client(string name, string grants, bool other = false, bool owner = false)
        {
            var t = other ? Guid.NewGuid() : tenant; var c = other ? Guid.NewGuid() : company; var slug = other ? tag + "other" : tag;
            if (other) Seed(t, c, slug);
            var user = new Account { Active = true, UserName = name + tag + "@example.test", EmailConfirmed = true, TwoFactorEnabled = grants != "" };
            Assert.True((await users.CreateAsync(user)).Succeeded);
            var role = new AccessRole { TenantId = t, CompanyId = c, Name = name, Grants = grants };
            var session = new Session { TenantId = t, CompanyId = c, UserId = user.Id, Stamp = user.SecurityStamp! };
            db.AddRange(role, session, new Membership { TenantId = t, CompanyId = c, UserId = user.Id, Active = true, Owner = owner, RoleId = role.Id });
            await db.SaveChangesAsync();
            var principal = await sp.GetRequiredService<SignInManager<Account>>().CreateUserPrincipalAsync(user);
            ((ClaimsIdentity)principal.Identity!).AddClaims([new("workspace", slug), new("sid", session.Id.ToString()), new("tenant", t.ToString()), new("company", c.ToString())]);
            var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost/api/v1/workforce/"), HandleCookies = false });
            client.DefaultRequestHeaders.Add("Cookie", "__Host-Workora=" + ticket.TicketDataFormat.Protect(new AuthenticationTicket(principal, IdentityConstants.ApplicationScheme)));
            client.DefaultRequestHeaders.Add("X-Workora", "web");
            return client;
        }
        using var manager = await Client("manager", "employees.manage,leave.manage,attendance.manage,publications.manage,reports.summary.export");
        using var employee = await Client("employee", "");
        using var maker = await Client("maker", "payroll.prepare");
        using var checker = await Client("checker", "payroll.approve");
        using var finalizer = await Client("finalizer", "payroll.finalize");
        using var stranger = await Client("stranger", "employees.manage,leave.manage,attendance.manage", true);
        async Task<int> Send(HttpClient client, string path, object body, Guid? key = null)
        {
            using var msg = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
            msg.Headers.Add("Idempotency-Key", (key ?? Guid.NewGuid()).ToString());
            using var res = await client.SendAsync(msg); return (int)res.StatusCode;
        }
        async Task<JsonElement> Read(HttpClient client) => await client.GetFromJsonAsync<JsonElement>("?month=2025-05-01");
        var config = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
        var prefix = $"Workforce:{tenant:N}:{company:N}:";
        var deviceKey = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        config[prefix + "DeviceKey"] = Convert.ToBase64String(deviceKey);
        OrgItem Item(string name, string kind = "departments") => new() { TenantId = tenant, CompanyId = company, Name = name, Kind = kind };
        var original = Item("Sales"); var transfer = Item("Support"); var title = Item("Associate", "designations");
        db.AddRange(original, transfer, title);
        await db.SaveChangesAsync();
        var create = new { name = "Tester", departmentId = original.Id, designationId = title.Id, email = "employee" + tag + "@example.test", day = "2025-05-01" };
        Assert.Equal(403, await Send(employee, "employee", create));
        var key = Guid.NewGuid();
        var retries = await Task.WhenAll(Send(manager, "employee", create, key), Send(manager, "employee", create, key));
        Assert.All(retries, x => Assert.Equal(204, x));
        var state = await Read(manager);
        Assert.Equal(1, state.GetProperty("employees").GetArrayLength());
        var employeeId = state.GetProperty("employeeId").GetGuid();
        Assert.Equal(404, (int)(await stranger.GetAsync("?employeeId=" + employeeId)).StatusCode);
        var version = state.GetProperty("employees")[0].GetProperty("details").GetProperty("version");
        Assert.Equal(400, await Send(manager, "employee", new { employeeId, name = "Cycle", version, managerId = employeeId }));
        Assert.Equal(204, await Send(manager, "employee", new { employeeId, name = "Updated", version, active = true, departmentId = transfer.Id, designationId = title.Id }));
        Assert.Equal(409, await Send(manager, "employee", new { employeeId, name = "Outdated", version }));
        Assert.Equal(2, (await Read(manager)).GetProperty("history").GetArrayLength());
        var history = (await Read(manager)).GetProperty("history");
        Assert.Equal("Support", history[0].GetProperty("department").GetString());
        Assert.Equal("Sales", history[1].GetProperty("department").GetString());
        Assert.Equal("Associate", history[1].GetProperty("designation").GetString());
        Assert.Equal(403, (int)(await employee.GetAsync("letters/" + employeeId)).StatusCode);
        Assert.Equal(404, (int)(await stranger.GetAsync("letters/" + employeeId)).StatusCode);
        var letter = await manager.GetFromJsonAsync<JsonElement>("letters/" + employeeId);
        Assert.Equal("Support", letter.GetProperty("department").GetString());
        Assert.False(letter.TryGetProperty("salary", out _));
        using var custodian = await Client("custodian", "employees.documents.manage");
        var objectId = Guid.NewGuid();
        var vault = System.IO.Directory.CreateTempSubdirectory("workora-vault");
        try
        {
            config[prefix + "CleanVault"] = vault.FullName;
            var path = System.IO.Directory.CreateDirectory(Path.Combine(vault.FullName, employeeId.ToString("N")));
            var bytes = "%PDF-1.7 synthetic fixture"u8.ToArray();
            await File.WriteAllBytesAsync(Path.Combine(path.FullName, objectId.ToString("N") + ".pdf"), bytes);
            var document = new { employeeId, id = objectId, name = "Test record" };
            Assert.Equal(400, await Send(custodian, "document", document));
            config[prefix + $"CleanHashes:{employeeId:N}:{objectId:N}"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
            Assert.Equal(204, await Send(custodian, "document", document));
            var docId = (await Read(employee)).GetProperty("docs")[0].GetProperty("id").GetGuid();
            Assert.Equal(404, (int)(await manager.GetAsync("documents/" + docId)).StatusCode);
            Assert.Equal(bytes, await employee.GetByteArrayAsync("documents/" + docId));
            Assert.Equal(204, await Send(custodian, "archive", new { employeeId, id = docId }));
            Assert.Equal(404, (int)(await employee.GetAsync("documents/" + docId)).StatusCode);
        }
        finally { vault.Delete(true); }
        foreach (var day in new[] { "2025-05-01", "2025-05-02", "2025-05-03", "2025-05-04" })
            Assert.Equal(204, await Send(manager, "shift", new { employeeId, day, start = day + "T09:00:00Z", end = day + "T17:00:00Z" }));
        Assert.Equal(204, await Send(manager, "holiday", new { day = "2025-05-03", name = "Holiday", paid = true }));
        Assert.Equal(204, await Send(manager, "leave-type", new { name = "Annual", paid = true }));
        var typeId = (await Read(manager)).GetProperty("types")[0].GetProperty("id").GetGuid();
        Assert.Equal(204, await Send(manager, "grant", new { employeeId, typeId, units = 1, day = "2025-05-01" }));
        Assert.Equal(204, await Send(employee, "request", new { employeeId, day = "2025-05-01", kind = "Correction", minutes = 480 }));
        var leave = await Task.WhenAll(new[] { "2025-05-02", "2025-05-04" }.Select(day => Send(employee, "request", new { employeeId, day, kind = "Leave", typeId })));
        Assert.Equal(new[] { 204, 400 }, leave.Order().ToArray());
        using var leaveOnly = await Client("leaveOnly", "leave.manage");
        using var attendanceOnly = await Client("attendanceOnly", "attendance.manage");
        async Task<JsonElement> Queue(HttpClient client) => (await Read(client)).GetProperty("reviewQueue");
        Assert.Equal(2, (await Queue(manager)).GetArrayLength());
        Assert.Equal("Leave", Assert.Single((await Queue(leaveOnly)).EnumerateArray()).GetProperty("kind").GetString());
        Assert.Equal("Correction", Assert.Single((await Queue(attendanceOnly)).EnumerateArray()).GetProperty("kind").GetString());
        Assert.Equal(0, (await Queue(stranger)).GetArrayLength());
        Assert.Equal(JsonValueKind.Null, (await Queue(employee)).ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Queue(maker)).ValueKind);
        Assert.True((await maker.GetFromJsonAsync<JsonElement>($"?month=2025-05-01&employeeId={employeeId}")).GetProperty("payrollBlockedByRequests").GetBoolean());
        Assert.False((await Read(manager)).GetProperty("payrollBlockedByRequests").GetBoolean());
        Assert.Equal(0, (await manager.GetFromJsonAsync<JsonElement>("?month=2025-04-01")).GetProperty("reviewQueue").GetArrayLength());
        foreach (var r in (await Read(manager)).GetProperty("requests").EnumerateArray())
        {
            var review = new { employeeId, id = r.GetProperty("id"), day = r.GetProperty("day"), typeId = r.GetProperty("typeId"), status = "Approved" };
            Assert.Equal(403, await Send(employee, "review", review));
            Assert.Equal(204, await Send(manager, "review", review));
        }
        Assert.Equal(0, (await Queue(manager)).GetArrayLength());
        Assert.False((await maker.GetFromJsonAsync<JsonElement>($"?month=2025-05-01&employeeId={employeeId}")).GetProperty("payrollBlockedByRequests").GetBoolean());
        var now = DateTimeOffset.UtcNow;

        var near = now.AddMinutes(-20);
        var punchDay = DateOnly.FromDateTime(near.UtcDateTime);
        config[prefix + "Geofence:Enabled"] = "true";
        config[prefix + "Geofence:Latitude"] = "10";
        config[prefix + "Geofence:Longitude"] = "10";
        config[prefix + "Geofence:RadiusMetres"] = "50";
        Assert.Equal(204, await Send(manager, "shift", new { employeeId, day = punchDay, start = near, end = now.AddMinutes(20) }));
        var punchKey = Guid.NewGuid();
        var punchInput = new { employeeId, day = punchDay, kind = "in", position = new { latitude = 10, longitude = 10, accuracy = 10 } };
        Assert.Equal(400, await Send(employee, "punch", punchInput with { position = new { latitude = 10, longitude = 10, accuracy = 100 } }));
        Assert.Equal(204, await Send(employee, "punch", punchInput, punchKey));
        Assert.Equal(204, await Send(employee, "punch", punchInput, punchKey));
        Assert.Equal(400, await Send(employee, "punch", punchInput));
        Assert.Equal(204, await Send(employee, "punch", punchInput with { kind = "out" }));
        var deviceDay = "2025-06-02";
        Assert.Equal(204, await Send(manager, "shift", new { employeeId, day = deviceDay, start = deviceDay + "T09:00:00Z", end = deviceDay + "T17:00:00Z" }));
        async Task Punch(string kind, int hour)
        {
            var eventId = Guid.NewGuid();
            var at = new DateTimeOffset(2025, 6, 2, hour, 0, 0, TimeSpan.Zero);
            var payload = $"{tenant:N}|{company:N}|{employeeId:N}|{eventId:N}|{deviceDay}|{kind}|{at.ToUnixTimeSeconds()}";
            var signature = Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(deviceKey, System.Text.Encoding.UTF8.GetBytes(payload)));
            var punch = new { employeeId, day = deviceDay, kind, id = eventId, start = at, reference = signature };
            Assert.Equal(403, await Send(manager, "device", punch with { reference = new string('0', 64) }));
            Assert.Equal(204, await Send(manager, "device", punch));
            Assert.Equal(204, await Send(manager, "device", punch));
        }
        await Punch("in", 9); await Punch("out", 18);
        var june = await manager.GetFromJsonAsync<JsonElement>("?month=2025-06-01");
        Assert.Equal(2, june.GetProperty("shifts")[0].GetProperty("events").GetArrayLength());
        Assert.Equal(204, await Send(employee, "request", new { employeeId, day = deviceDay, kind = "Overtime", minutes = 60 }));
        var overtime = (await manager.GetFromJsonAsync<JsonElement>("?month=2025-06-01")).GetProperty("requests")[0];
        Assert.Equal(204, await Send(manager, "review", new { employeeId, day = deviceDay, id = overtime.GetProperty("id"), status = "Approved" }));
        var comp = new { employeeId, typeId, day = deviceDay, units = 1 };
        Assert.Equal(204, await Send(manager, "comp-off", comp));
        Assert.Equal(400, await Send(manager, "comp-off", comp));
        var carry = new { employeeId, day = "2026-01-01", units = 1, typeId };
        Assert.Equal(204, await Send(manager, "carry", carry));
        Assert.Equal(409, await Send(manager, "carry", carry));
        Assert.Equal(204, await Send(manager, "shift", new { employeeId, day = "2026-01-05", start = "2026-01-05T21:00:00Z", end = "2026-01-06T04:00:00Z" }));
        Assert.Equal(204, await Send(employee, "request", new { employeeId, day = "2026-01-05", kind = "Leave", typeId }));
        var january = await employee.GetFromJsonAsync<JsonElement>("?month=2026-01-01");
        var cancel = new { employeeId, day = "2026-01-05", id = january.GetProperty("requests")[0].GetProperty("id"), typeId, status = "Cancelled" };
        Assert.Equal(204, await Send(employee, "review", cancel));
        Assert.Equal(403, await Send(employee, "review", cancel));
        Assert.Equal(1m, (await employee.GetFromJsonAsync<JsonElement>("?month=2026-01-01")).GetProperty("types")[0].GetProperty("balance").GetDecimal());
        Assert.Equal(204, await Send(maker, "salary", new { employeeId, day = "2025-06-01", basic = 5000, allowance = 600, currency = "INR" }));
        Assert.Equal(204, await Send(maker, "salary", new { employeeId, day = "2025-05-01", basic = 4000, allowance = 400, currency = "INR" }));
        var run = new { employeeId, day = "2025-05-01", divisor = 4, minimumMinutes = 240, reference = "Synthetic", adjustments = new { bonus = 100, otherDeduction = 25, rates = new { pf = new { basis = 750, percent = 10 } } } };
        Assert.Equal(204, await Send(maker, "run", run));
        Assert.Equal(400, await Send(maker, "run", run));
        var draft = (await Read(maker)).GetProperty("slip");
        var withdraw = new { employeeId, id = draft.GetProperty("id"), status = "Draft" };
        Assert.Equal(403, await Send(checker, "void", withdraw));
        Assert.Equal(204, await Send(maker, "void", withdraw));
        Assert.Equal(204, await Send(maker, "run", run));
        var slip = (await Read(maker)).GetProperty("slip");
        Assert.Equal(3300m, slip.GetProperty("net").GetDecimal());
        Assert.Equal(JsonValueKind.Null, (await Read(employee)).GetProperty("slip").ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Read(manager)).GetProperty("salary").ValueKind);
        var totals = (await Read(maker)).GetProperty("reconciliation")[0];
        Assert.True(totals.GetProperty("balanced").GetBoolean());
        Assert.Equal(3300m, totals.GetProperty("net").GetDecimal());
        Assert.Equal(JsonValueKind.Null, (await Read(manager)).GetProperty("reconciliation").ValueKind);
        var id = slip.GetProperty("id");
        foreach (var status in new[] { "Draft", "Calculated", "Validated", "Submitted", "Approved", "Finalized" })
        {
            var command = new { employeeId, id, status };
            if (status == "Submitted") Assert.Equal(403, await Send(maker, "advance", command));
            Assert.Equal(204, await Send(status switch { "Submitted" => checker, "Approved" or "Finalized" => finalizer, _ => maker }, "advance", command));
        }
        Assert.Equal("Published", (await Read(employee)).GetProperty("slip").GetProperty("status").GetString());
        Assert.Equal(403, await Send(maker, "void", new { employeeId, id, status = "Published" }));
        Assert.Equal(403, await Send(finalizer, "advance", new { employeeId, id, status = "Published" }));
        async Task<JsonElement> Summary(HttpClient client) => await client.GetFromJsonAsync<JsonElement>("overview?day=2025-05-01");
        Assert.Equal(403, (int)(await employee.GetAsync("overview?day=2025-05-01&export=true")).StatusCode);
        Assert.Equal(200, (int)(await manager.GetAsync("overview?day=2025-05-01&export=true")).StatusCode);
        var managerView = await manager.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");
        Assert.Contains("employees.manage", managerView.GetProperty("rights").EnumerateArray().Select(x => x.GetString()));
        Assert.False(managerView.GetProperty("setupRequired").GetBoolean());
        var memberView = await employee.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");
        Assert.Empty(memberView.GetProperty("rights").EnumerateArray());
        Assert.False(memberView.GetProperty("setupRequired").GetBoolean());
        using var pendingOwner = await Client("pendingOwner", "", owner: true);
        var locked = await pendingOwner.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");
        Assert.True(locked.GetProperty("setupRequired").GetBoolean());
        Assert.Empty(locked.GetProperty("rights").EnumerateArray());
        using var owner = await Client("verifiedOwner", "employees.manage", owner: true);
        var ownerView = await owner.GetFromJsonAsync<JsonElement>("/api/v1/dashboard/summary");
        Assert.Contains("users.manage", ownerView.GetProperty("rights").EnumerateArray().Select(x => x.GetString()));
        Assert.DoesNotContain("payroll.prepare", ownerView.GetProperty("rights").EnumerateArray().Select(x => x.GetString()));
        const string excel = "summary.xlsx?day=2025-05-01";
        Assert.Equal(403, (int)(await employee.GetAsync(excel)).StatusCode);
        using var book = new System.IO.Compression.ZipArchive(new MemoryStream(await manager.GetByteArrayAsync(excel)));
        using var sheetXml = book.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        Assert.Contains("Support", System.Xml.Linq.XElement.Load(sheetXml).Value);
        var dashboard = (await Summary(manager)).GetProperty("metrics");
        Assert.Equal(1, dashboard.GetProperty("Active employees now").GetInt32());
        Assert.Equal(1, dashboard.GetProperty("Present on date").GetInt32());
        Assert.Empty((await Summary(employee)).GetProperty("metrics").EnumerateObject());
        var policy = new { kind = "Policy", name = "Remote work", reference = "Synthetic policy" };
        Assert.Equal(403, await Send(employee, "publish", policy));
        Assert.Equal(204, await Send(manager, "publish", policy));
        Assert.Equal(409, await Send(manager, "publish", policy));
        var policyVersion = (await Summary(employee)).GetProperty("publications")[0].GetProperty("id").GetGuid();
        Assert.Equal(404, await Send(stranger, "acknowledge", new { id = policyVersion }));
        Assert.Equal(204, await Send(employee, "acknowledge", new { id = policyVersion }));
        Assert.True((await Summary(employee)).GetProperty("publications")[0].GetProperty("read").GetBoolean());
        Assert.Equal(204, await Send(manager, "publish", new { policy.kind, policy.name, version = policyVersion, reference = "Revised" }));
        Assert.False((await Summary(employee)).GetProperty("publications")[0].GetProperty("read").GetBoolean());
        Assert.Equal(404, await Send(employee, "acknowledge", new { id = policyVersion }));
        var weeks = new { employeeId, day = "2026-03-08", start = "2026-03-08T09:00:00Z", end = "2026-03-08T17:00:00Z", units = 3 };
        Assert.Equal(403, await Send(employee, "shift", weeks));
        Assert.Equal(204, await Send(manager, "shift", weeks));
        Assert.Equal(400, await Send(manager, "shift", new { employeeId, day = "2026-03-01", start = "2026-03-01T09:00:00Z", end = "2026-03-01T17:00:00Z", units = 2 }));
        Assert.Equal(3, (await manager.GetFromJsonAsync<JsonElement>("?month=2026-03-01")).GetProperty("shifts").GetArrayLength());
        using var settings = await Client("settings", "requests.configure");
        using var first = await Client("first", "requests.review");
        using var second = await Client("second", "requests.review");
        var enable = new { revision = 0, dualReview = true };
        Assert.Equal(403, await Send(employee, "../request-settings", enable));
        Assert.Equal(204, await Send(settings, "../request-settings", enable));
        Assert.Equal(409, await Send(settings, "../request-settings", enable));
        using var recruiter = await Client("recruiter", "recruitment.request,recruitment.review");
        using var hiringOne = await Client("hiringOne", "recruitment.review");
        using var hiringTwo = await Client("hiringTwo", "recruitment.review");
        var job = new { id = Guid.NewGuid(), details = "New team", jobTitle = "Engineer", headcount = 2 };
        var decision = $"../requests/{job.id}/approve";
        Assert.Equal(403, await Send(employee, "../requests", job));
        Assert.Equal(400, await Send(recruiter, "../requests", job with { headcount = 0 }));
        Assert.Equal(204, await Send(recruiter, "../requests", job));
        Assert.Equal(204, await Send(recruiter, "../requests", job));
        Assert.Equal(409, await Send(recruiter, "../requests", job with { headcount = 3 }));
        Assert.Equal(403, await Send(recruiter, decision, new {}));
        Assert.Equal(403, await Send(first, decision, new {}));
        async Task<JsonElement> Inbox(HttpClient client) => (await client.GetFromJsonAsync<JsonElement>("../employee-services")).GetProperty("inbox");
        Assert.Equal(0, (await Inbox(first)).GetArrayLength());
        Assert.Equal("Engineer", (await Inbox(hiringOne))[0].GetProperty("jobTitle").GetString());
        Assert.Equal(204, await Send(hiringOne, decision, new {}));
        Assert.Equal(403, await Send(hiringOne, decision, new {}));
        async Task<JsonElement> Plan(HttpClient user, string range = "") =>
            (await user.GetFromJsonAsync<JsonElement>("../employee-services" + range)).GetProperty("hiringPlan");
        Assert.Equal(JsonValueKind.Null, (await Plan(first)).ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Plan(hiringOne)).ValueKind);
        var otherRecruiter = await Client("otherRecruiter", "recruitment.request");
        using (otherRecruiter) Assert.Equal(0, (await Plan(otherRecruiter)).GetArrayLength());
        Assert.Equal(0, (await Plan(recruiter, "?from=2000-01-01&to=2000-01-31")).GetArrayLength());
        var pendingPlan = (await Plan(recruiter))[0];
        Assert.Equal(2, pendingPlan.GetProperty("pending").GetInt64());
        Assert.Equal(0, pendingPlan.GetProperty("approved").GetInt64());
        Assert.Equal(204, await Send(hiringTwo, decision, new {}));
        var approvedPlan = (await Plan(recruiter))[0];
        Assert.Equal("Engineer", approvedPlan.GetProperty("title").GetString());
        Assert.Equal(0, approvedPlan.GetProperty("pending").GetInt64());
        Assert.Equal(2, approvedPlan.GetProperty("approved").GetInt64());
        Assert.Equal("Approved", (await recruiter.GetFromJsonAsync<JsonElement>("../employee-services")).GetProperty("requests")[0].GetProperty("status").GetString());
        var serviceId = Guid.NewGuid();
        Assert.Equal(204, await Send(employee, "../requests", new { id = serviceId, details = "Synthetic request" }));
        Assert.Equal(204, await Send(settings, "../request-settings", new { revision = 1, dualReview = false }));
        var approve = $"../requests/{serviceId}/approve";
        Assert.Equal(204, await Send(first, approve, new { }));
        Assert.Equal(403, await Send(first, approve, new { }));
        async Task<string?> Status() => (await employee.GetFromJsonAsync<JsonElement>("../employee-services")).GetProperty("requests")[0].GetProperty("status").GetString();
        Assert.Equal("Pending", await Status());
        Assert.Equal(204, await Send(second, approve, new { }));
        Assert.Equal("Approved", await Status());
        Assert.Equal(403, await Send(manager, "birthday", new { employeeId, active = true, day = "2000-05-01" }));
        Assert.Equal(204, await Send(employee, "birthday", new { employeeId, active = true, day = "2000-05-01" }));
        Assert.Equal(1, (await Summary(manager)).GetProperty("metrics").GetProperty("Opted-in birthdays on date").GetInt32());
        Assert.Equal(JsonValueKind.Null, (await Read(manager)).GetProperty("sharedBirthday").ValueKind);
        Assert.Equal(204, await Send(employee, "birthday", new { employeeId, active = false }));
        Assert.Equal(204, await Send(manager, "publish", new { kind="Notice", name="Sales only", reference="Team update", departmentId=original.Id }));
        Assert.DoesNotContain((await Summary(employee)).GetProperty("publications").EnumerateArray(), p => p.GetProperty("title").GetString()=="Sales only");
        var intake = System.IO.Directory.CreateTempSubdirectory("workora-intake");
        try
        {
            config[prefix+"Quarantine"] = intake.FullName;
            async Task<int> Upload(HttpClient client, string value)
            {
                using var pdf = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(value));
                pdf.Headers.ContentType = new("application/pdf");
                return (int)(await client.PostAsync("uploads/"+employeeId,pdf)).StatusCode;
            }
            Assert.Equal(403, await Upload(manager,"%PDF-1.7 sample"));
            Assert.Equal(400, await Upload(custodian,"invalid-file"));
            Assert.Equal(202, await Upload(custodian,"%PDF-1.7 sample"));
            Assert.Single(intake.GetFiles("*.pending"));
            Assert.Empty((await Read(employee)).GetProperty("docs").EnumerateArray());
        }
        finally { intake.Delete(true); }
        var rotation = new { employeeId, day="2026-04-06", start="2026-04-06T09:00:00Z", end="2026-04-06T17:00:00Z" };
        var roster = new { rows=new[]{rotation} };
        Assert.Equal(403,await Send(employee,"batch/shift",roster));
        Assert.Equal(400,await Send(manager,"batch/shift",new {rows=new[]{rotation,rotation}}));
        var batchKey=Guid.NewGuid();
        Assert.Equal(204,await Send(manager,"batch/shift",roster,batchKey));
        Assert.Equal(204,await Send(manager,"batch/shift",roster,batchKey));
        Assert.Equal(204,await Send(manager,"leave-type",new {name="Flexible",active=true,paid=true}));
        var flexible=(await Read(manager)).GetProperty("types").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="Flexible").GetProperty("id").GetGuid();
        var allowance=new {employeeId,typeId=flexible,day=rotation.day,units=1m};
        Assert.Equal(204,await Send(manager,"accrue",allowance));
        Assert.Equal(400,await Send(manager,"accrue",allowance));
        Assert.Equal(204,await Send(employee,"request",new {employeeId,typeId=flexible,day=rotation.day,kind="Leave",minutes=240}));
        var april=await employee.GetFromJsonAsync<JsonElement>("?month=2026-04-01");
        var half=april.GetProperty("requests")[0].GetProperty("id");
        Assert.Equal(400,await Send(manager,"expire",allowance));
        Assert.Equal(204,await Send(manager,"review",new {employeeId,typeId=flexible,day=rotation.day,id=half,status="Approved"}));
        Assert.Equal(204,await Send(manager,"expire",new {employeeId,typeId=flexible,day=rotation.day,units=0.5m}));
        var draftRow=new {employeeId,day=rotation.day,divisor=1,minimumMinutes=360,reference="Synthetic partial",adjustments=new {bonus=0}};
        Assert.Equal(204,await Send(maker,"batch/run",new {rows=new[]{draftRow}}));
        Assert.Equal(2800m,(await maker.GetFromJsonAsync<JsonElement>("?month=2026-04-01")).GetProperty("slip").GetProperty("net").GetDecimal());
        using var recruit = await Client("recruit", "");
        var row = new { name="New employee",day="2025-09-01",email="recruit"+tag+"@example.test" };
        Assert.Equal(409,await Send(manager,"batch/employee",new {rows=new[]{row,row}}));
        Assert.Equal(204,await Send(manager,"batch/employee",new {rows=new[]{row}}));
        Assert.Equal(2,(await Read(manager)).GetProperty("employees").GetArrayLength());
    }
}
