import { describe, expect, it } from "vitest";
import { lernMinuten, tempoJeMinute } from "./lernzeit";

describe("Lernzeit-Darstellung (B-781)", () => {
  it("rundet auf Minuten, mindestens eine sobald Zeit gezählt ist", () => {
    // Rot, wenn 20 s als 0 min erscheinen (dann sähe ein Kind mit Antworten „keine Zeit“) oder 0 s als 1 min.
    expect([lernMinuten(0), lernMinuten(20), lernMinuten(90), lernMinuten(600)]).toEqual([0, 1, 2, 10]);
  });

  it("nennt das Tempo erst ab einer gezählten Minute", () => {
    // Rot, wenn 5 Antworten in 20 s „15 je Minute“ ergeben (Rauschen) oder die Rechnung Antworten durch Sekunden teilt.
    expect(tempoJeMinute(5, 20)).toBeNull();
    expect(tempoJeMinute(9, 180)).toBe(3);
    expect(tempoJeMinute(10, 90)).toBe(6.7);
  });
});
