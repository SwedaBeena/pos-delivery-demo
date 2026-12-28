# POS delivery — concept demo

A small ASP.NET Core (minimal API) demo of a **field engineer's terminal delivery wizard**: verify the terminal serial against the assignment, capture the receiver and documents, take a signature on a canvas, and submit with a unique delivery reference.

The interesting part is **idempotent submission**: the same reference sent twice returns the first result instead of creating a second delivery — the pattern that makes retrying safe when the on-site connection is flaky.

```bash
dotnet run
# open http://localhost:5xxx (the console prints the URL)
```

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/assignment` | the terminal assigned to the engineer (fictional) |
| POST | `/api/deliveries` | submit a delivery: `{ reference, tid, serialNo, receiverName, receiverQid, receiverMobile, documents[], signed, latitude, longitude }` |
| GET | `/api/deliveries` | recorded deliveries |

Validation mirrors the real workflow shape: serial must match the assignment, receiver ID is 11 digits, ID front and back are mandatory, and a signature is required.

**Demo scope:** in-memory store, fictional data (Maple Deli, TID 10010206), simulated document capture. Original code written to illustrate the workflow category — not an employer system, no client data, no live services.
