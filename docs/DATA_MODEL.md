# Datenmodell und Invarianten

IDs: stabile string/128-bit IDs oder deterministisch erzeugte numerische IDs, niemals Unity InstanceID. DefinitionId namespaced, EntityId unique in save; references validated at load. Values: cents `long` checked arithmetic, quantity fixed precision (Wh, ml or liters scaled, grams, minutes), world coords quantized cm, date integer minute, rates basis points. Store source/target and effective interval; no float currency. Immutable definitions and explicit state DTOs. Every domain mutation through command.

| Entity | Key fields / relations | Constraints |
|---|---|---|
| WorldState | schema, scenario, clock, RNG streams, next IDs, revision | single authority; no dangling required refs |
| Scenario/RuleProfile | seed, map, difficulty, calendar, tax/permit/weather config | validated ranges; version pinned |
| LandParcel/Lease | polygon, ownership, price, term, rights | non-overlap owned boundaries; lease expiration events |
| Pitch | polygon, category, number, capacity, hookups, surface, condition | unique number; within authorized land; no overlapping committed buildings |
| Facility/Room | definition, footprint, construction, open hours, capacity, condition, staff/utility requirements | operation only when prerequisites valid |
| UtilityNode/Edge/Meter | type, endpoints, capacity, efficiency, readings, availability | matching network type; nonnegative use; capacity constraints |
| PathNode/Edge | pedestrian/vehicle, width, access, cost | no invalid endpoints; connectivity validation |
| Booking/BookingLine | group, pitch/unit, interval [arrival,departure), quote/version, channel, deposit, status | no active overlap for same unit; group atomic allocation |
| GuestGroup/Guest | booking, budget, party, preferences, needs, mobility, memory | budget not negative; valid access interval |
| AccessCredential/Vehicle | group/worker/visitor, plate token, zones, expiry, parked pitch | no duplicate active assignment; revoke checkout |
| Employee/Contract | role, qualifications, pay, shift, vacation, motivation, department | one active task at a time; calendar validated |
| WorkOrder/Claim | type, target, priority, skill, duration, remaining, actor, inputs, due, status | one active claim; exactly-once completion |
| Equipment | owner, location, condition, fuel, hours, reservation | single actor; no negative resource |
| InventoryLot | SKU, unit, count, expiry, warehouse, cost | count >= reserved >= 0; FEFO |
| PurchaseOrder/Delivery | supplier, lines, price, ETA, status, invoice | partial delivery tracked; no double receipt |
| Recipe/Sale | inputs, output, tax profile, payer, cost center | stock and payment atomic |
| JournalEntry/Posting | source command, date, account, signed cents, cost center | sum=0 per entry; unique source idempotency key |
| Invoice/Payment | lines, due, balances, linked ledger | paid <= due except explicit credit; no duplicate payment |
| Loan/Insurance | schedule, rate, principal, coverage, claim, deductible | balance nonnegative; settlements traceable |
| Inspection/Permit | scope, checklist, findings, deadline, status | no opening while prohibited; resolved evidence |
| Incident/Complaint/Review | source, guest, zone, severity, policy outcome | valid booking/review relation; no duplicate review |
| Weather/Event | seed stream, interval, impacts, resolution | same seed => same logical event sequence |
| Marketing/Competitor | budget, channel, segments, rates, rating | demand inputs bounded; no hidden free funds |
| EventSession/Rental | schedule, seats/equipment, bookings, return | capacity and item reservation respected |
| Concession/SeasonContract | scope, fixed/variable rent, terms, counterpart | no double-operated facility; effective interval |

## State machines
Booking: Quote → Held (expiring) → Confirmed → CheckedIn → CheckedOut; Held/Confirmed → Cancelled/NoShow; partial group changes atomic. Checkout releases occupation and access, triggers cleaning and final invoice. Construction: Planned → Ordered → Building → Inspection → Ready → Operational ↔ Suspended → Decommissioned. Work: Pending → Claimed → InProgress → Completed; Claimed/InProgress → Pending on release/reassign (preserve valid progress); → Failed/Cancelled with reason and reservation cleanup. Invoice: Draft → Issued → PartPaid → Paid, or Credit/Void via reversal. Contract: Proposed → Active → Notice → Ended. Incident: Open → Assigned → Resolved/Escalated. Save migration is not a game state transition; it must preserve money, occupancy, claims and identity.

## Indexes and invariants
Reservation interval index per unit; spatial index per chunk; task index by skill/zone/priority; schedules by next tick; ledger by date/account/cost center; inventory by SKU/expiry; access by credential; content by definition ID. Rebuild indexes on load, no persistence dependency on iteration order. Validate global consistency at save and in test/debug; incremental validations in hot path. Deleted facilities with financial history retain tombstone/reference display name. Cancellation refunds based on original quote. Version fields for mod/content and commands; migrations test old fixtures and round-trip. No automatic money or item creation except explicit journaled opening balances, purchases, approved rewards or configured sandbox actions.
