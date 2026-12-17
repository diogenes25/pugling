import { act, fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import { VocabRefPicker } from "./VaterExerciseCreate";
import { emptyExtra, type Row } from "./exerciseConfig";
import type { VocabularyResponse } from "../lib/types";

/*
 * „+ anlegen & wählen“ mit einem Wort, das es im Store schon gibt (`reuseExisting`): der Server gibt den vorhandenen
 * Eintrag zurück, und der steht womöglich nicht auf der einen Seite der Store-Liste. Der Chip muss trotzdem „Wort→Übersetzung“
 * zeigen, nicht den rohen Schlüssel. In der E2E-Suite (`vater-von-null`) fiel das nur auf, wenn andere Specs „tree“ schon
 * angelegt hatten – hier steht der Fall ohne diese Abhängigkeit.
 */

function Rahmen() {
  const [selected, setSelected] = useState<{ key: string; vocabularyId: number }[]>([]);
  const [extra, setExtra] = useState<Row>(emptyExtra("Vocabulary"));
  return <VocabRefPicker selected={selected} setSelected={setSelected} extra={extra} setExtra={setExtra} />;
}

afterEach(() => vi.restoreAllMocks());

describe("VocabRefPicker, anlegen & wählen", () => {
  // Rot, wenn quickAdd die Beschriftung nicht merkt: dann stünde „tree_2“ (der Schlüssel) im Chip.
  it("beschriftet ein wiederverwendetes Wort außerhalb der Store-Seite mit Wort und Übersetzung", async () => {
    // Die Store-Seite kennt das Wort nicht – es liegt weiter hinten.
    vi.spyOn(api, "vocabulary").mockResolvedValue({ items: [], total: 0 } as unknown as Awaited<ReturnType<typeof api.vocabulary>>);
    vi.spyOn(api, "vocabTags").mockResolvedValue([]);
    vi.spyOn(api, "createVocabulary").mockResolvedValue(
      { id: 42, key: "tree_2", word: "tree", translation: "Baum" } as unknown as VocabularyResponse);
    // AuthProvider: `useAsync` hängt für den 401-Fall an `useAuth`.
    render(<AuthProvider><Rahmen /></AuthProvider>);

    fireEvent.change(screen.getByLabelText("Neu: Wort"), { target: { value: "tree" } });
    fireEvent.change(screen.getByLabelText("Übersetzung"), { target: { value: "Baum" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "+ anlegen & wählen" })); });

    const chip = await screen.findByText("tree→Baum");
    expect(chip.closest(".token")).toBeTruthy();
    expect(screen.queryByText("tree_2")).toBeNull();
  });
});
