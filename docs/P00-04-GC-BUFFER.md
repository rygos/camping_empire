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
- Repeat native qualifications on new binaries. Check
  frameBufferGrowthDetected=false and identical initial/final capacity
  (65536 in qualification runs).
- The operator waived the full-duration repeat on 13.12.2026 and selected
  URP on the existing full-duration evidence. The short qualification does
  not reach the old growth threshold or confirm that the original peak is
  gone in full runs. Operator visual acceptance remains open. See
  [ADR-012](adr/ADR-012-urp-selection.md).

## Unity and repository verification

Implementation `6ba1b95d3b5593219b7091b6cd84f5d19100bc7a`, PR #37.
GitHub runs [49170286668](https://github.com/rygos/camping_empire/actions/runs/49170286668)
and [49170294124](https://github.com/rygos/camping_empire/actions/runs/49170294124)
passed with 0 validator errors and 52/52 Python tests.

Fresh-checkout EditMode attempts both reported 108/108 in NUnit XML, but
Unity exited with SIGSEGV after test completion (CLI exit 6). One stack
contained `PLATFORM_hid_enumerate`, the other contained two unknown frames.
GitHub statuses 61469709081 and 61469843235 correctly recorded failures.
The unchanged third attempt with `python3 tools/ci/local_unity.py --mode
EditMode --publish --ref refs/heads/render/p00-04n-gc-buffer` passed
108/108 with exit 0, authenticated status 61470040144. The prior PlayMode
run on the same SHA passed 1/1 with exit 0, status 61469745752 (same command
with `--mode PlayMode`). Private XML, logs and summary hashes are under
`TestResults/local-ci/<implementation SHA>/`. The exit crash can recur.

## Native verification

`manual-pr37/operator-build-and-benchmark.sh` built four Development
players with Unity 6000.7.0f1 using `ReferenceFixture.Generate` and
`ReferenceBenchmarkBuild.Build` on both pipelines and desktop targets.
Each build completed successfully and identified the corresponding Linux
x86-64 ELF or Windows x86-64 PE32+ player. All 1224 build file hashes were
rechecked. Shared benchmark, runtime and editor sources matched. The
generator retained identical fixture hashes on rerun. Unity reserialized
URP settings and generated build defaults in the disposable checkout.
Rendering code and packages matched the build inputs. The HDRP build
introduced no project-input delta. Native Windows runtime stays deferred
under ADR-011.

All four Linux Vulkan runs used `--ce-qualification` at their respective
widths and 1440 height. They exited 0 with `CE_BENCHMARK_PASS`
after 6 s warmup and 12 s measurement, with 65536 initial and final maximum
frame-buffer capacity and no growth. Independent CSV reduction checked
timing nearest ranks, measurement boundaries, native timestamp order,
route coverage, memory slots and peaks, and allocation counts and peaks
for 27751 frames and 48 memory samples.

| Pipeline | Width | Frames | GPU p95 (ms) | GC peak (bytes) |
|---|---:|---:|---:|---:|
| URP | 2560 | 10983 | 1.450 | 392324 |
| URP | 3440 | 9568 | 1.977 | 392362 |
| HDRP | 2560 | 3962 | 3.990 | 403140 |
| HDRP | 3440 | 3238 | 5.330 | 408104 |

All four `--ce-capture-only` runs exited 0. `verify_native_capture.py`
verified 20 PNGs and four manifests. The 2560 day, night, interior and rain
pairs were visually inspected. HDRP has brighter daytime lighting and
deeper shadows. URP has clearer detail in the wet scene and a conspicuous
ceiling hotspot in the interior. The night scene remains dark in both
pipelines. Both use development proxy art. Operator visual acceptance
remains open.

Private evidence is under
`TestResults/local-ci/<implementation SHA>/manual-pr37/operator-20261213T221837Z/`.
It includes build and capture hash manifests, qualification CSV and JSON
paths, settings diffs, and the 2560 comparison sheet. The benchmark script
was stopped at the start of the first full-duration run before measurement.
No v3 full-duration result is claimed.
