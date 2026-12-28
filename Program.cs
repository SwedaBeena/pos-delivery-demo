// POS delivery demo — the field engineer's delivery wizard, as an API.
// Original demo code with fictional data. The engineer verifies the terminal serial,
// captures the receiver, documents and signature, and submits with a unique reference:
// a REPEATED send with the same reference returns the first result (idempotent retry),
// which is what makes flaky on-site connectivity safe.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

var db = new Database();

// the terminal assigned to the signed-in engineer (fictional)
app.MapGet("/api/assignment", () => db.Assignment);

app.MapPost("/api/deliveries", (DeliveryRequest body) =>
{
    var errors = body.Validate(db);
    if (errors.Count > 0) return Results.BadRequest(new { errors });

    // idempotency: the same reference returns the first result instead of a second delivery
    if (db.FindByReference(body.Reference) is { } existing)
        return Results.Ok(new DeliveryResult(existing.Reference, existing.Tid, "Duplicate: the first result was returned", existing.DeliveredAt.ToString("dd-MMM-yyyy HH:mm")));

    var delivery = db.Add(body);
    return Results.Created($"/api/deliveries/{delivery.Id}",
        new DeliveryResult(delivery.Reference, delivery.Tid, "Delivery recorded", delivery.DeliveredAt.ToString("dd-MMM-yyyy HH:mm")));
});

app.MapGet("/api/deliveries", () => db.Deliveries.Select(d => new DeliveryResult(d.Reference, d.Tid, "Delivery recorded", d.DeliveredAt.ToString("dd-MMM-yyyy HH:mm"))));

app.Run();

// ---------- in-memory model (demo only - no database) ----------

record AssignmentDto(string Tid, string SerialNo, string MerchantName, string City);

record DeliveryRequest(string Reference, string Tid, string SerialNo, string ReceiverName,
    string ReceiverQid, string ReceiverMobile, string[] Documents, bool Signed, double? Latitude, double? Longitude);

record DeliveryResult(string Reference, string Tid, string Message, string DeliveredAt);

class Delivery
{
    public int Id { get; set; }
    public required string Reference { get; set; }
    public required string Tid { get; set; }
    public DateTime DeliveredAt { get; set; }
}

class Database
{
    public AssignmentDto Assignment { get; } = new("10010206", "A8809907622", "Maple Deli", "Sharjah");
    private readonly object _gate = new();
    private readonly List<Delivery> _deliveries = [];
    private int _id;

    public IEnumerable<Delivery> Deliveries { get { lock (_gate) return _deliveries.ToList(); } }

    public Delivery? FindByReference(string reference)
    {
        lock (_gate) return _deliveries.FirstOrDefault(d => d.Reference == reference);
    }

    public Delivery Add(DeliveryRequest body)
    {
        lock (_gate)
        {
            var delivery = new Delivery { Id = ++_id, Reference = body.Reference, Tid = body.Tid, DeliveredAt = DateTime.Now };
            _deliveries.Add(delivery);
            return delivery;
        }
    }
}

static class Validation
{
    public static List<string> Validate(this DeliveryRequest body, Database db)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(body.Reference)) errors.Add("Reference is required");
        if (body.Tid != db.Assignment.Tid) errors.Add($"TID {body.Tid} is not assigned to you");
        if (!string.Equals(body.SerialNo?.Trim(), db.Assignment.SerialNo, StringComparison.OrdinalIgnoreCase))
            errors.Add("Serial number does not match the terminal assigned in the system");
        if (string.IsNullOrWhiteSpace(body.ReceiverName) || body.ReceiverName.Trim().Length < 2) errors.Add("Receiver name is required");
        if (body.ReceiverQid is null || !System.Text.RegularExpressions.Regex.IsMatch(body.ReceiverQid, @"^\d{11}$")) errors.Add("Receiver ID must be 11 digits");
        if (body.ReceiverMobile is null || !System.Text.RegularExpressions.Regex.IsMatch(body.ReceiverMobile, @"^\d{8,15}$")) errors.Add("Mobile must be 8-15 digits");
        if (body.Documents == null || !body.Documents.Contains("ID front") || !body.Documents.Contains("ID back"))
            errors.Add("ID front and back are required");
        if (!body.Signed) errors.Add("The receiver must sign");
        return errors;
    }
}
