# Comparing the silent-trip figures with the NTA's official reliability figures

This note compares the project's own reliability estimate with the figures the National Transport Authority
(NTA) publishes for its bus contracts. The purpose is an outside check: are the project's numbers in a
believable range, and where and why do they differ?

## What the NTA publishes

The NTA measures the reliability of its Public Service Obligation (PSO) bus contracts with the
**Lost Kilometre Rate**, defined in its reliability reports as:

> Number of Lost Kilometres (Km) = Total Scheduled Services (Km) − Total Services Operated (Km)
>
> Lost Kilometre Rate (%) = Number of Lost KM (Km) / Total Scheduled Services (Km) × 100

The reports also say that:

* "Total Services Operated is determined by the AVL (Automatic Vehicle Location) system which is installed on each
  bus", the same kind of on-bus tracking that feeds the public GTFS-Realtime vehicle positions.
* Lost kilometres "do not include bus services (whole or partial routes) which could not be operated for reasons
  outside of the control of" the operator (for example road closures, major events or extreme weather), as
  approved by the NTA.
* Some days are left out completely, "due to AVL technical issues", or because of events such as the Dublin Half
  Marathon or St. Patrick's Day.
* Since 2020 the standard is a Lost Kilometre Rate of **2% or less for each route** in each four-week period.

Network totals per four-week period, from the NTA's reliability reports (Q3 2023 to Q2 2025, the most recent
published). The page numbers refer to the PDFs listed under [Sources](#sources).

| Period | Dublin Bus | Bus Éireann |
| --- | --- | --- |
| Nov 2024 (P12) | 1.7% (p. 3) | 1.4% (p. 3) |
| Dec 2024 (P13) | 1.6% (p. 3) | 1.7% (p. 3) |
| Jan–Jun 2025 (P1–P6) | 1.4% to 2.3% (p. 2) | 0.9% to 1.9% (p. 2) |
| Highest in the report | 5.6%, Jun–Jul 2023 (p. 5) | 4.3%, Dec 2023 (p. 5) |

Reliability has improved over the period: Dublin Bus was between 2.6% and 5.6% in the second half of 2023, and
both operators have mostly been at or under 2% since late 2024. The Dublin Bus report also has route-by-route
tables (pp. 6–8), which would allow a comparison by route.

The NTA's "PSO Bus Performance Dashboard", which its pages point to for newer figures, was still an empty page
in December 2026, so no official figures were found for the period this project collected data.

## The project's figures

From the Reliability page (bus routes only, probably-untracked routes left out):

| Period | Predicted trips | Cancelled | Never seen | Silent |
| --- | --- | --- | --- | --- |
| 13–26 Nov 2026 | 217,541 | 2.6% | 5.9% | 4.0% |
| 4–17 Dec 2026 | 212,412 | 2.5% | 6.5% | 4.5% |
| 4–17 Dec 2026, without 14 Dec (tracking gap) | 196,395 | | 5.8% | 3.8% |

## How the two compare

The project's silent share (about 4%) is roughly **twice** the NTA's recent lost-kilometre rate (about 1.5–2.3%
since late 2024), and
the share of trips never seen (about 6%) is about three times as high. The numbers are in the same range, so the
method is believable, but they are not measuring the same thing:

1. **Trips, not kilometres.** The project counts whole trips. The NTA counts kilometres, so a trip that ran only
   part of its route loses only part of its kilometres.
2. **Excused losses.** The NTA leaves out losses outside the operator's control and whole days with AVL problems.
   The project counts everything, and only flags unusual days (it does not remove them).
3. **Public feed versus internal records.** The NTA uses the operator's own AVL records, which can be corrected
   afterwards. The project only sees what the public GTFS-Realtime feed showed at the time. A bus that ran but
   dropped out of the public feed is "silent" here and "operated" for the NTA.
4. **Different periods and operators.** The official figures are for 2023–2025, Dublin Bus and Bus Éireann only.
   The project covers November–December 2026 and every bus operator in the feeds.

## What this means for the results

* A silent trip should be read as "a trip with no evidence that it ran" rather than "a trip that did not run".
  The gap between about 4% silent and about 2% lost kilometres suggests that a large part of silent trips are
  tracking gaps in the public feed rather than real ghost buses.
* The project's lower bound for trips that did not run is the cancelled share (about 2.5%), which is already
  close to the official rate. Its upper bound is the never-seen share (about 6%).
* The NTA itself removes days "due to AVL technical issues". This supports the project's decision to flag days
  like 14 December 2026, rather than treat them as normal days.

## Next steps

* Ask NTA API Support whether lost-kilometre figures by route for November 2026 to March 2027 can be shared, so
  that the same routes and the same period can be compared.
* Check the dashboard page again before the final report.

## Sources

All checked on 26 December 2026.

* NTA, *Dublin Bus Direct Award Contract Reliability Report, Q3 2023 to Q2 2025*:
  [Download the Dublin Bus reliability report](https://www.nationaltransport.ie/wp-content/uploads/2025/11/Q3-2023-to-Q2-2025-Dublin-Bus-Performance-Report-Reliability.pdf)
  (definitions p. 1, figures pp. 2–5, route-by-route tables pp. 6–8)
* NTA, *Bus Éireann Direct Award Contract PSO Services Reliability Report, Q3 2023 to Q2 2025*:
  [Download the Bus Éireann reliability report](https://www.nationaltransport.ie/wp-content/uploads/2025/11/Q3-2023-to-Q2-2025-Bus-Eireann-Performance-Report-Reliability.pdf)
  (definitions p. 1, figures pp. 2–5, chart p. 6)
* NTA, Operator Performance page (links to the reports above):
  [Operator Performance](https://www.nationaltransport.ie/public-transport-services/public-transport-contracts/operator-performance/)
* NTA, PSO Bus Performance Dashboard (an empty placeholder page at the time):
  [PSO Bus Performance Dashboard](https://www.nationaltransport.ie/public-transport-services/public-transport-contracts/operator-performance/pso-bus-performance-dashboard/pso-bus-performance-dashboard/)
* Project figures: `reports/2026-11-29.md` (13–26 November) and the Reliability page's day-by-day table, run
  locally on 18 December 2026 against a copy of the server database (4–17 December).

Note on the NTA PDFs: several tables are headed "Punctuality" although they contain lost-kilometre figures, and
some period dates have typos (for example "January 1st 2024" in the 2025 section). The figures used here are
the "KMs Lost (%)" values.
