# P00-04n – Measurement buffer allocation investigation

Issue #36, parent #7. Original full-duration v2 evidence remains unchanged in
P00-04-FULL-BENCHMARK.md and its SHA256 manifest.

All six URP CSVs contain 14,680,328 allocated bytes at line 65539 (header
included), corresponding to measured row 65538. The prior row is the first
insertion beyond the 65,536 initial list capacity. The counter reports the
last completed frame, so the one-row offset is consistent with buffer growth.
The preceding row records four scoped events and 3.24–3.81 ms of harness
Update time; the peak row records one scoped event and 0.0033–0.0059 ms
harness time. Peak wall intervals range 4.62–5.06 ms. The elapsed time varies
from 128.53 to 137.73 s and the route segment changes from 0 to 1 with
resolution. This strongly implicates benchmark list growth rather than a
fixed route transition. No allocation stack trace was collected, so exact
byte attribution remains unproven.

## Correction

The runtime reserves all five measured-frame list capacities before warmup:
262144 rows for full runs, 65536 for short qualification, none for capture
only. Identical reservation for both pipelines. This is intentionally larger
than the largest original run (111518 rows). Summary v3 exposes initial and
final maximum capacity and growth detection. Any growth makes the result
INCOMPLETE, retaining raw data. Existing timing windows, CSV columns, GC
scope and all other qualification conditions remain unchanged. No GC bytes
are subtracted. Reservation changes process memory baseline: compare
new v3 runs against one another, not against v2 as an isolated pipeline
memory improvement.

## Required verification

- Exact-head Unity EditMode and PlayMode plus hosted CI.
- Rebuild dedicated players from the revised source, including Windows
  cross-builds as required by ADR-011. Native Windows runtime remains deferred.
- Repeat native qualifications and full matrix on new binaries. Check
  frameBufferGrowthDetected=false and identical initial/final capacity
  (262144 in full runs). Inspect the old threshold and reported GC maxima;
  do not infer disappearance of the peak from unit tests.
- Operator visual acceptance and pipeline decision remain open.
