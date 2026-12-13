# P00-04m – Full-duration native reference benchmark

Issue #34 (parent #7). Linux Development players from exact revision
8e943dc89cfb2fcfce81f053989f440673a2eb1b, accepted in PR #31. No Unity
source, package or ProjectSettings changes between that revision and
main 5e0d559. Both Linux build file manifests rechecked successfully
(303 URP and 289 HDRP files). Windows cross-build evidence remains in
P00-04-EVIDENCE.md; Windows native runtime NOT RUN under ADR-011.

## Execution and integrity

Operator ran 12/12 native Vulkan full-duration runs, suffix
20261213-221729, alternating width and pipeline order in repetition 2.
Each used 60 s warmup, 120 s measured interval, 1440 height, scale 1,
uncapped rendering, the `PC` quality profile in URP or `High Fidelity` in
HDRP, and a shared day/night/interior/rain route. Ryzen 5 7500F,
RX 6800 RADV, Linux Garuda, Vulkan driver 26.3.1, Unity 6000.7.0f1.
All logs contain CE_BENCHMARK_PASS, no incomplete/fail marker found.
The operator shell was configured to stop on a nonzero exit; no separate
persisted exit-code transcript was available. All 12 summary configurations
match. 835303 measured wall frames and 1440 memory samples total.

Independently reduced every frames.csv and memory.csv using numeric
nearest-rank sorting and compared to summary.json: count, p50/p95/p99/max
for wall, CPU, GPU and harness, monotonic elapsed and unique native
timestamps, measurement interval [60,180), route counts, rain count
reported for route 3, 120 consecutive one-second memory slots and four
memory peaks, GC and scoped allocation event totals and peaks. All matched.
No missing GC/harness frame samples; GPU timing coverage exceeds 99.9%
in each run. Rain particle presence itself is reported by the runtime,
not independently measured from CSV. No capture decoding or visual review
in this step. Raw artifacts stay local; 36 SHA256 values recorded in
[P00-04-FULL-BENCHMARK.sha256](P00-04-FULL-BENCHMARK.sha256), relative
to the respective player directory (URP or HDRP). Player paths recorded in
the private PR #31 operator evidence URP-Linux-path.txt / HDRP-Linux-path.txt.
The reduction was executed via direct CSV reads and independent JS calculations,
not a new versioned verifier; Python and awk external-access execution
were rejected by MCP policy. No runtime source changes.

## Per-run results

Times in ms, memory in bytes (sampled peaks). CPU and GPU are asynchronous
native timing metrics, not additive. Wall is the measured frame interval.

| Pipeline | Width | Rep | Frames | Wall p50 | Wall p95 | Wall p99 | CPU p50 | CPU p95 | GPU p50 | GPU p95 | RSS peak | Resident VRAM peak |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| URP | 2560 | 1 | 111518 | 0.903 | 1.484 | 1.569 | 0.900 | 1.483 | 0.873 | 1.451 | 443346944 | 259207168 |
| URP | 2560 | 2 | 110136 | 0.915 | 1.504 | 1.587 | 0.913 | 1.502 | 0.886 | 1.470 | 441860096 | 255270912 |
| URP | 2560 | 3 | 110083 | 0.915 | 1.504 | 1.592 | 0.912 | 1.502 | 0.886 | 1.469 | 442437632 | 255270912 |
| URP | 3440 | 1 | 95877 | 0.978 | 2.027 | 2.104 | 0.976 | 2.026 | 0.950 | 1.995 | 445775872 | 320593920 |
| URP | 3440 | 2 | 95635 | 0.981 | 2.036 | 2.128 | 0.978 | 2.035 | 0.951 | 1.998 | 443109376 | 320495616 |
| URP | 3440 | 3 | 94778 | 0.989 | 2.038 | 2.150 | 0.987 | 2.036 | 0.955 | 1.996 | 447569920 | 320888832 |
| HDRP | 2560 | 1 | 39821 | 2.686 | 4.107 | 4.216 | 2.681 | 4.102 | 2.580 | 4.009 | 824520704 | 1568653312 |
| HDRP | 2560 | 2 | 39695 | 2.699 | 4.128 | 4.241 | 2.694 | 4.125 | 2.592 | 4.031 | 822988800 | 1568587776 |
| HDRP | 2560 | 3 | 39862 | 2.674 | 4.106 | 4.217 | 2.671 | 4.101 | 2.586 | 4.021 | 820948992 | 1568419840 |
| HDRP | 3440 | 1 | 32877 | 3.086 | 5.399 | 5.447 | 3.086 | 5.398 | 3.009 | 5.323 | 822968320 | 1860403200 |
| HDRP | 3440 | 2 | 32536 | 3.131 | 5.470 | 5.599 | 3.129 | 5.461 | 3.026 | 5.355 | 817737728 | 1860399104 |
| HDRP | 3440 | 3 | 32485 | 3.146 | 5.466 | 5.618 | 3.144 | 5.457 | 3.034 | 5.355 | 820936704 | 1860456448 |

| Pipeline | Width | Rep | GC total bytes | GC peak bytes | Harness events total | Harness events peak |
|---|---:|---:|---:|---:|---:|---:|
| URP | 2560 | 1 | 65580362 | 14680328 | 570860 | 4000 |
| URP | 2560 | 2 | 65788896 | 14680328 | 571961 | 3986 |
| URP | 2560 | 3 | 65544686 | 14680328 | 569609 | 4000 |
| URP | 3440 | 1 | 65058556 | 14680328 | 555982 | 4000 |
| URP | 3440 | 2 | 65063754 | 14680328 | 556034 | 4000 |
| URP | 3440 | 3 | 65034516 | 14680328 | 555356 | 4000 |
| HDRP | 2560 | 1 | 47898758 | 402994 | 507691 | 4061 |
| HDRP | 2560 | 2 | 47853172 | 399184 | 507358 | 4061 |
| HDRP | 2560 | 3 | 47738756 | 406702 | 506329 | 4047 |
| HDRP | 3440 | 1 | 47583358 | 415646 | 500303 | 4047 |
| HDRP | 3440 | 2 | 47541810 | 410192 | 499914 | 4061 |
| HDRP | 3440 | 3 | 47545318 | 396868 | 500375 | 4041 |

## Comparison and limitations

Median of three per-run p95 GPU values, not pooled percentiles:

| Width | URP median (min-max) | HDRP median (min-max) | HDRP / URP |
|---|---:|---:|---:|
| 2560 | 1.46936 (1.45060-1.46976) | 4.02060 (4.00932-4.03080) | 2.74 |
| 3440 | 1.99588 (1.99476-1.99844) | 5.35456 (5.32276-5.35472) | 2.68 |

Median sampled RSS peaks at 2560/3440: URP 421.9/425.1 MiB,
HDRP 784.9/782.9 MiB. Median sampled resident VRAM peaks: URP
243.4/305.7 MiB, HDRP 1495.9/1774.2 MiB (6.14x/5.80x).
URP has a reproducible 14680328-byte GC peak in all six runs, unlike
HDRP (399184-415646 bytes except 396868 in rep 3 at 3440).
Investigate the cause before extrapolating; frame GC includes harness,
no scene-only allocation or direct event-to-byte conversion. Worst
wall-frame maxima range 18.75-22.61 ms across the entire matrix.
No thermal telemetry or background load log was collected.
Both pipelines have substantial headroom in this small proxy scene;
no assertion about final photorealistic art or resort-scale simulation,
equal visual quality, release performance, Windows runtime, or G00.
URP has the performance advantage for this fixture. The operator selected
URP separately in [ADR-012](adr/ADR-012-urp-selection.md). Operator visual
acceptance remains open.
