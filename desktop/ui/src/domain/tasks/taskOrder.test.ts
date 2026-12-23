import { describe, expect, it } from "vitest";
import { task } from "./taskFixtures";
import { byRank, columnTasks, compareRank, dropIndex, placeRank, rankBetween, rankNeighbours } from "./taskOrder";

const first = task({ id: "a", rank: "a", status: "todo" });
const second = task({ id: "b", rank: "b", status: "todo" });
const third = task({ id: "c", rank: "c", status: "todo" });
const column = [first, second, third];

describe("rankNeighbours", () => {
  it("top_of_column_should_send_only_the_task_below", () => {
    expect(rankNeighbours(column, "x", 0)).toEqual({ beforeTaskId: "a" });
  });

  it("middle_of_column_should_send_both_neighbours", () => {
    expect(rankNeighbours(column, "x", 2)).toEqual({ afterTaskId: "b", beforeTaskId: "c" });
  });

  it("end_of_column_should_send_only_the_task_above", () => {
    expect(rankNeighbours(column, "x", 3)).toEqual({ afterTaskId: "c" });
  });

  it("empty_column_should_send_no_neighbours", () => {
    expect(rankNeighbours([], "x", 0)).toEqual({});
  });

  it("moving_down_inside_a_column_should_ignore_the_moved_task", () => {
    expect(rankNeighbours(column, "a", 1)).toEqual({ afterTaskId: "b", beforeTaskId: "c" });
  });

  it("index_out_of_range_should_be_clamped", () => {
    expect(rankNeighbours(column, "x", 99)).toEqual({ afterTaskId: "c" });
    expect(rankNeighbours(column, "x", -4)).toEqual({ beforeTaskId: "a" });
  });
});

describe("dropIndex", () => {
  it("drop_before_a_card_should_use_its_position_without_the_moved_task", () => {
    expect(dropIndex(column, "a", "c")).toBe(1);
  });

  it("drop_at_the_end_should_append", () => {
    expect(dropIndex(column, "a", null)).toBe(2);
  });

  it("unknown_target_should_append", () => {
    expect(dropIndex(column, "x", "gone")).toBe(3);
  });
});

describe("rankBetween", () => {
  it("should_sort_between_its_neighbours", () => {
    const rank = rankBetween("a", "c");
    expect(compareRank("a", rank)).toBe(-1);
    expect(compareRank(rank, "c")).toBe(-1);
  });

  it("should_find_room_between_adjacent_keys", () => {
    const rank = rankBetween("a", "b");
    expect(rank > "a" && rank < "b").toBe(true);
  });

  it("should_place_before_the_first_and_after_the_last", () => {
    expect(rankBetween(null, "a") < "a").toBe(true);
    expect(rankBetween("z", null) > "z").toBe(true);
    expect(rankBetween(null, null)).toBe("V");
  });

  it("should_keep_order_when_repeatedly_inserted_at_the_top", () => {
    let top = "V";
    for (let step = 0; step < 30; step += 1) {
      const next = rankBetween(null, top);
      expect(next < top).toBe(true);
      top = next;
    }
  });

  it("place_rank_should_use_the_neighbour_ranks", () => {
    const rank = placeRank(column, { afterTaskId: "a", beforeTaskId: "b" });
    expect(rank > "a" && rank < "b").toBe(true);
  });
});

describe("columnTasks", () => {
  it("should_filter_by_status_and_sort_by_ordinal_rank", () => {
    const upper = task({ id: "upper", rank: "Z", status: "todo" });
    const lower = task({ id: "lower", rank: "a", status: "todo" });
    const done = task({ id: "done", rank: "0", status: "done" });

    expect(columnTasks([lower, done, upper], "todo").map((candidate) => candidate.id)).toEqual(["upper", "lower"]);
    expect([second, first].sort(byRank).map((candidate) => candidate.id)).toEqual(["a", "b"]);
  });
});
