# Costs and usage limits

## Purpose

Laneforge records the tokens and price of each agent turn, and shows the account limits of each agent.

## Costs

- `AgentEventApplier` prices each reported usage once and writes one `CostRecord` in the same unit of work. Reports never price again, so a new price does not change the past.
- Prices are in `Costs/Pricing/model-prices.json`, embedded in App. A new model needs an entry there.
- The running total an agent reports covers one agent session. `/clear` starts a new one. `TotalCostUsd` of a session spans all of them, and `EarlierCostUsd` holds the part the current agent session does not report. Change both only through `SessionCosts`.
- `LaneTokens/` sums tokens per lane and time range in SQL, for the Usage tab and for the share of each lane in the limits panel.
- Cost records stay when a lane, session or repository is deleted.

## Usage limits

- `UsageLimitsState` is the only place that changes limits. The refresh job and pushes from agents feed it.
- The last good reading is stored and shown after a restart.
