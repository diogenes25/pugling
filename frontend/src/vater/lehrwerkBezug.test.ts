import { describe, expect, it } from "vitest";
import { lehrwerkBezug } from "./lehrwerkBezug";

describe("lehrwerkBezug (B-590)", () => {
  it("nennt Reihe, Unit und Seite in dieser Reihenfolge", () => {
    expect(lehrwerkBezug({ seriesName: "Access", seriesUnitLabel: "Unit 4", bookPages: "42–43" })).toBe("Access · Unit 4 · S. 42–43");
  });
  it("lässt fehlende Teile weg statt leere Trenner zu setzen", () => {
    expect(lehrwerkBezug({ seriesName: "Access", seriesUnitLabel: "Unit 4", bookPages: null })).toBe("Access · Unit 4");
    expect(lehrwerkBezug({ seriesName: null, seriesUnitLabel: "Unit 4", bookPages: "  " })).toBe("Unit 4");
  });
  it("trimmt auch Reihe und Unit", () => {
    expect(lehrwerkBezug({ seriesName: " ", seriesUnitLabel: " Unit 4 " })).toBe("Unit 4");
  });
  it("liefert null ohne jede Angabe", () => {
    expect(lehrwerkBezug({})).toBeNull();
  });
});
