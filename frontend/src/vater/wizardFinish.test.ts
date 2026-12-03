import { describe, expect, it } from "vitest";
import {
  dosisZeile, haekchenZeile, KlassenarbeitFehlt, kurzeVokabellisten, leiterText, newWizardProgress, planVorgaben, runWizardFinish,
  stageScheduleFor, terminProblem,
} from "./wizardFinish";
import type { WizardFinishInput, WizardWriter } from "./wizardFinish";
import { ApiError } from "../lib/api";
import type { CreateChildDto, CreateKlassenarbeitDto, CreatePlanDto, CreatePositionDto } from "../lib/types";

/**
 * Der Abschluss des Lehrplan-Assistenten – die teuerste Doppelklick-Stelle der App: hier entstehen bei
 * zwei Klicks im selben Tick nicht eine doppelte Mutation, sondern **zwei Kinder samt zwei Lehrplänen und
 * allen Positionen**, und das auf dem meistbegangenen Weg eines neuen Vaters.
 *
 * Zwei Dinge, die man leicht verwechselt und die dieselbe Ablage benutzen: die **Wiederaufnahme** nach
 * einem Fehler (sequenziell) und der **Wiedereintritt** (nebenläufig). Beide stehen unten.
 */

/** Ein Mitschreiber statt `api.ts`: er hält fest, was aufgerufen wurde, und darf auf Kommando scheitern. */
function schreiber(fehler: { bei: "child" | "plan" | "position" | "classTest"; wann?: number } | null = null) {
  const kinder: CreateChildDto[] = [];
  const arbeiten: CreateKlassenarbeitDto[] = [];
  const plaene: CreatePlanDto[] = [];
  const positionen: { planId: number; dto: CreatePositionDto }[] = [];
  const writer: WizardWriter = {
    async createChild(dto) {
      kinder.push(dto);
      if (fehler?.bei === "child") throw new Error("Kind ging nicht");
      return { id: 100 + kinder.length };
    },
    async createPlan(dto) {
      plaene.push(dto);
      if (fehler?.bei === "plan") throw new Error("Plan ging nicht");
      return { id: 200 + plaene.length };
    },
    async addPosition(planId, dto) {
      positionen.push({ planId, dto });
      if (fehler?.bei === "position" && positionen.length === (fehler.wann ?? 1)) throw new Error("Übung ist leer");
      return {};
    },
    async createClassTest(dto) {
      arbeiten.push(dto);
      if (fehler?.bei === "classTest") throw new Error("Arbeit ging nicht");
      return { klassenarbeit: { id: 300 + arbeiten.length } };
    },
  };
  return { writer, kinder, plaene, positionen, arbeiten };
}

const POSITION: Omit<CreatePositionDto, "exerciseId"> = {
  cadence: "Daily", stage: 4, goalThreshold: 80, useLeitner: true, requireTypedTest: true,
  pointsGoalMet: 20, penaltyCoins: 5, comboThreshold: 5, comboBonusPoints: 5,
};

function auftrag(ueber: Partial<WizardFinishInput> = {}): WizardFinishInput {
  return {
    newChild: { name: "Lena", schoolType: "Gymnasium" },
    existingChildId: null,
    plan: { title: "Englisch – Unit 1", subjectId: 3, durationDays: 14, startDate: "2026-08-01" },
    exerciseIds: [11, 12],
    position: POSITION,
    titleOf: (id) => `Übung ${id}`,
    // Vorgabe „alles Vokabeln": die Stufen-Weiche prüfen die Fälle unten ausdrücklich.
    typeOf: () => "Vocabulary",
    ...ueber,
  };
}

describe("runWizardFinish – Wiedereintritt", () => {
  it("legt bei zwei Klicks im selben Tick ein Kind und einen Plan an", async () => {
    const s = schreiber();
    const progress = newWizardProgress();
    const eingabe = auftrag();

    // Beide Aufrufe starten, bevor der erste sein erstes `await` hinter sich hat – genau der Doppelklick.
    const [erster, zweiter] = await Promise.all([
      runWizardFinish(progress, eingabe, s.writer),
      runWizardFinish(progress, eingabe, s.writer),
    ]);

    expect(s.kinder).toHaveLength(1);
    expect(s.plaene).toHaveLength(1);
    expect(s.positionen).toHaveLength(2);
    expect(erster).toBe(201);
    // Der zweite Durchgang liefert `null` – kein Fehler, der Bildschirm tut schlicht nichts.
    expect(zweiter).toBeNull();
  });

  it("gibt nach dem Durchgang wieder frei – der Assistent ist nicht einmalig", async () => {
    const s = schreiber();
    const progress = newWizardProgress();

    await runWizardFinish(progress, auftrag(), s.writer);
    // Zweiter Anlauf **nach** dem ersten: er findet Kind und Plan vor und legt nur nichts Neues an.
    const nochmal = await runWizardFinish(progress, auftrag(), s.writer);

    expect(nochmal).toBe(201);
    expect(s.kinder).toHaveLength(1);
    expect(s.positionen).toHaveLength(2);
  });
});

describe("runWizardFinish – Wiederaufnahme nach einem Fehler", () => {
  it("legt kein zweites Kind an, wenn der Plan gescheitert ist", async () => {
    const kaputt = schreiber({ bei: "plan" });
    const progress = newWizardProgress();

    await expect(runWizardFinish(progress, auftrag(), kaputt.writer)).rejects.toThrow("Plan ging nicht");
    expect(kaputt.kinder).toHaveLength(1);
    expect(progress.childId).toBe(101);

    // Zweiter Anlauf mit heilem Server: das Kind ist vermerkt, es entsteht nur der fehlende Plan.
    const heil = schreiber();
    const planId = await runWizardFinish(progress, auftrag(), heil.writer);

    expect(heil.kinder).toHaveLength(0);
    expect(planId).toBe(201);
    // Der Plan hängt am **schon angelegten** Kind, nicht an einem neuen.
    expect(heil.plaene[0].childId).toBe(101);
  });

  it("setzt bei den Positionen dort fort, wo es hakte", async () => {
    const kaputt = schreiber({ bei: "position", wann: 2 });
    const progress = newWizardProgress();
    const eingabe = auftrag({ exerciseIds: [11, 12, 13] });

    await expect(runWizardFinish(progress, eingabe, kaputt.writer)).rejects.toThrow(/Übung 12/);
    expect(progress.positions).toEqual([11]);

    const heil = schreiber();
    await runWizardFinish(progress, eingabe, heil.writer);

    // Nur die beiden offenen – Übung 11 stand schon, ein zweites Mal wäre eine doppelte Position.
    expect(heil.positionen.map((p) => p.dto.exerciseId)).toEqual([12, 13]);
    expect(heil.plaene).toHaveLength(0);
  });

  it("nennt im Fehler die Übung, die es traf – der Server tut das nicht", async () => {
    const s = schreiber({ bei: "position", wann: 1 });

    await expect(runWizardFinish(newWizardProgress(), auftrag(), s.writer))
      // Backticks, weil der erwartete Text selbst ein Anführungszeichen trägt.
      .rejects.toThrow(`„Übung 11": Übung ist leer Der Plan ist angelegt – nimm die Übung ab und versuche es erneut.`);
  });
});

/*
 * B-1453: eine Vokabelliste unter fünf Wörtern nimmt der Server nur mit `allowShortList` (B-596). Der Assistent fragt vorher
 * einmal nach und schickt das Feld genau für die bestätigten Listen.
 */
describe("runWizardFinish – kurze Vokabellisten", () => {
  // `wordCount` und die Grenze kommen vom Server (Katalogzeile bzw. Manifest `minWordsToAssign`); `itemCount` sind Karten.
  const info = new Map<number, { type: string; itemCount?: number | null; wordCount?: number | null }>([
    [1, { type: "Vocabulary", itemCount: 4, wordCount: 4 }],
    [2, { type: "Vocabulary", itemCount: 5, wordCount: 5 }],
    [3, { type: "Vocabulary", itemCount: 0, wordCount: 0 }],
    [4, { type: "Cloze", itemCount: 3, wordCount: null }],
    [5, { type: "Vocabulary", itemCount: null, wordCount: null }],
    // „In beide Richtungen": drei Wörter sind sechs Karten – die Grenze zählt Wörter.
    [7, { type: "Vocabulary", itemCount: 6, wordCount: 3 }],
  ]);
  const grenze = (type: string) => (type === "Vocabulary" ? 5 : null);

  // Rot, wenn die Grenze bei 6 liegt (2 käme dazu), eine leere Liste gefragt wird (sie ist „noch nicht gefüllt“, nicht kurz),
  // ein Typ ohne Grenze mitzählt, eine unbekannte Wortzahl als kurz gilt – oder Karten statt Wörter zählen (7 fiele heraus).
  it("findet nur Listen unter der Grenze des Servers, gezählt in Wörtern", () => {
    expect(kurzeVokabellisten([1, 2, 3, 4, 5, 6, 7], (id) => info.get(id), grenze)).toEqual([1, 7]);
  });

  // Rot, wenn die Zahl im Frontend stünde: die Grenze 4 des Servers macht die Vier-Wort-Liste lang genug.
  it("nimmt die Grenze aus dem Manifest", () => {
    expect(kurzeVokabellisten([1, 7], (id) => info.get(id), () => 4)).toEqual([7]);
    expect(kurzeVokabellisten([1, 7], (id) => info.get(id), () => undefined)).toEqual([]);
  });

  // Rot, wenn die Ablehnung den halben Plan stehen lässt, obwohl der Vater bestätigt, oder ohne Bestätigung trotzdem zuweist.
  it("fragt nach, wenn der Server die Liste trotzdem als zu kurz ablehnt, und wiederholt mit allowShortList", async () => {
    const s = schreiber();
    const abgelehnt = s.writer.addPosition;
    let erster = true;
    s.writer.addPosition = async (planId, dto) => {
      if (dto.exerciseId === 12 && erster) {
        erster = false;
        await abgelehnt(planId, dto);
        throw new ApiError(400, "only 3 words", "t-1", "vocabulary_list_too_short");
      }
      return abgelehnt(planId, dto);
    };
    const gefragt: number[] = [];

    await runWizardFinish(newWizardProgress(), auftrag({ kurzeListeBestaetigen: (id) => { gefragt.push(id); return true; } }), s.writer);

    expect(gefragt).toEqual([12]);
    expect(s.positionen.map((p) => [p.dto.exerciseId, p.dto.allowShortList ?? false])).toEqual([[11, false], [12, false], [12, true]]);

    const t = schreiber();
    t.writer.addPosition = async () => { throw new ApiError(400, "only 3 words", "t-1", "vocabulary_list_too_short"); };
    await expect(runWizardFinish(newWizardProgress(), auftrag({ kurzeListeBestaetigen: () => false }), t.writer))
      .rejects.toThrow(/Der Plan ist angelegt/);
  });

  // Rot, wenn das Feld fehlt (der Server lehnte die bestätigte Liste ab) oder an jede Position geht (eine unbestätigte
  // kurze Liste käme ohne Rückfrage in den Plan).
  it("schickt allowShortList nur für die bestätigten Listen", async () => {
    const s = schreiber();

    await runWizardFinish(newWizardProgress(), auftrag({ exerciseIds: [11, 12], kurzeListenErlaubt: [12] }), s.writer);

    expect(s.positionen[0].dto).not.toHaveProperty("allowShortList");
    expect(s.positionen[1].dto).toMatchObject({ exerciseId: 12, allowShortList: true });
  });
});

describe("runWizardFinish – der Auftrag", () => {
  it("nimmt das bestehende Kind, ohne eines anzulegen", async () => {
    const s = schreiber();

    const planId = await runWizardFinish(
      newWizardProgress(), auftrag({ newChild: null, existingChildId: 42 }), s.writer);

    expect(s.kinder).toHaveLength(0);
    expect(s.plaene[0].childId).toBe(42);
    expect(planId).toBe(201);
  });

  it("gibt jeder Position die Feinschliff-Werte und ihre eigene Übung", async () => {
    const s = schreiber();

    await runWizardFinish(newWizardProgress(), auftrag(), s.writer);

    expect(s.positionen.map((p) => p.planId)).toEqual([201, 201]);
    expect(s.positionen[0].dto).toEqual({ ...POSITION, exerciseId: 11 });
    expect(s.positionen[1].dto).toEqual({ ...POSITION, exerciseId: 12 });
  });

  /*
   * Die „Test-Stufe" des Feinschliffs ist die Vokabel-Skala, und jeder Typ liest die Zahl anders: 2 heißt
   * bei der Vokabel „Selbstcheck", bei der Zuordnung „mit Ablenkern". Ungefiltert verwandelte das Ziel
   * „Rückstand aufholen" (Stufe 2) jede gewählte Zuordnung in Multiple-Choice – unsichtbar, weil der
   * Testmodus des Vaters weiter Freitext zeigte.
   */
  it("schickt die Stufe nur an Vokabelübungen", async () => {
    const s = schreiber();

    await runWizardFinish(newWizardProgress(), auftrag({
      exerciseIds: [11, 12],
      typeOf: (id) => (id === 11 ? "Vocabulary" : "Matching"),
    }), s.writer);

    expect(s.positionen[0].dto).toEqual({ ...POSITION, exerciseId: 11 });
    // Ohne `stage` entscheidet der Server: Übungs-Vorgabe, sonst Typ-Vorgabe.
    expect(s.positionen[1].dto).not.toHaveProperty("stage");
    // Alles andere aus dem Feinschliff gilt weiter – gefiltert wird genau ein Feld.
    expect(s.positionen[1].dto.goalThreshold).toBe(80);
    expect(s.positionen[1].dto.pointsGoalMet).toBe(20);
  });

  /*
   * B-477: Die Tagesdosis des Feinschliffs gilt für alle Übungen – eine Liste kann aber als Menge werten (ungeordnet),
   * und dort lehnt der Server jede Dosis ab (B-04, Entscheidung 9). Ungefiltert brach das Anlegen mitten im Plan ab.
   * Rot, sobald die Liste die Dosis wieder bekommt; die Vokabelübung daneben behält sie.
   */
  it("schickt keine Tagesdosis an Listen", async () => {
    const s = schreiber();

    await runWizardFinish(newWizardProgress(), auftrag({
      exerciseIds: [11, 12],
      position: { ...POSITION, newItemsPerDay: 10 },
      typeOf: (id) => (id === 11 ? "Vocabulary" : "List"),
    }), s.writer);

    expect(s.positionen[0].dto.newItemsPerDay).toBe(10);
    expect(s.positionen[1].dto.newItemsPerDay).toBe(0);
    // Gefiltert wird nur die Dosis: der Kasten bleibt, wie der Feinschliff ihn setzt.
    expect(s.positionen[1].dto.useLeitner).toBe(true);
  });
});

// B-480: der Überblick nennt eine Tagesdosis nur, wo sie eine Position bekommt. Rot, wenn „höchstens 10 … (außer Listen)"
// stehen bleibt, obwohl jede gewählte Übung eine Liste ist (keine Position bekommt dann eine Dosis).
describe("Überblick – Tagesdosis", () => {
  it("nennt die Dosis nur, wenn eine Nicht-Liste sie bekommt", () => {
    expect(dosisZeile(true, 10, ["Vocabulary", "List"])).toMatch(/^höchstens 10/);
    expect(dosisZeile(true, 10, ["List", "List"])).toMatch(/^keine – Listen bekommen keine Tagesdosis/);
    expect(dosisZeile(false, 10, ["Vocabulary"])).toBe("keine – alle Inhalte ab dem ersten Tag");
    expect(dosisZeile(true, 0, ["Vocabulary"])).toBe("keine – alle Inhalte ab dem ersten Tag");
  });
});

/*
 * B-423: das Ziel „Klassenarbeit" leitet aus dem Termin Planende, Stufenleiter und die Klassenarbeit selbst ab.
 */
describe("Klassenarbeit – Ableitungen (B-423)", () => {
  // AK 3. Rot, wenn `stageScheduleFor` den Schwellentag falsch rundet (`floor` statt `ceil`: 7 → 3, 14 → 5; ohne `+ 1`: 3, 3, 5).
  it("legt die Tipp-Stufe nach dem ersten Drittel: n = 7, 9, 14 → Tag 4, 4, 6", () => {
    expect(stageScheduleFor(7, 4)).toEqual([{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 4 }]);
    expect(stageScheduleFor(9, 4)[1].dayNumber).toBe(4);
    expect(stageScheduleFor(14, 5)).toEqual([{ dayNumber: 1, stage: 2 }, { dayNumber: 6, stage: 5 }]);
  });

  // Rot, wenn ein geänderter Schwellentag Tag 1 überschreibt (dann begänne der Plan getippt) oder hinter das Planende fiele.
  it("klemmt einen geänderten Schwellentag in den Plan", () => {
    expect(stageScheduleFor(7, 4, 1)[1].dayNumber).toBe(2);
    expect(stageScheduleFor(7, 4, 30)[1].dayNumber).toBe(7);
    expect(stageScheduleFor(7, 4, 5)[1].dayNumber).toBe(5);
  });

  // AK 1. Rot, wenn der leere Termin durchgeht oder die Grenze um einen Tag verrutscht (`< heute + 1`, `<= heute + 2`).
  it("verlangt einen Termin frühestens übermorgen", () => {
    expect(terminProblem("", "2026-11-14")).toBe("Termin fehlt.");
    expect(terminProblem("2026-11-15", "2026-11-14")).toMatch(/^Frühestens am 16\.11\.2026/);
    expect(terminProblem("2026-11-16", "2026-11-14")).toBeNull();
  });

  // AK 2. Rot, wenn die Dauer bis zum Termin statt bis zum Vortag reicht (`+ 1`) – dann endete der Plan am Tag der Arbeit.
  it("lässt den Plan heute beginnen und am Vortag des Termins enden", () => {
    const v = planVorgaben("Klassenarbeit", { startDate: "2026-11-20", durationDays: 30 }, "2026-11-14", "2026-11-22", 4, "");
    // Ende = Start + Dauer − 1 (StudyPlansController) = 14. + 8 − 1 = 21.11.
    expect(v).toEqual({
      startDate: "2026-11-14", durationDays: 8, klassenarbeitTermin: "2026-11-22",
      stageSchedule: [{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 4 }],
    });
  });

  // AK 6. Rot, wenn die Ableitung nicht am Ziel hängt – dann bekämen „Aufholen"/„Regelmäßig" Leiter, Arbeit und Termin-Dauer.
  it("lässt die Ziele „Aufholen“ und „Regelmäßig“ unverändert", () => {
    for (const ziel of ["Aufholen", "Regelmaessig"]) {
      expect(planVorgaben(ziel, { startDate: "2026-11-20", durationDays: 30 }, "2026-11-14", "2026-11-22", 4, ""))
        .toEqual({ startDate: "2026-11-20", durationDays: 30, stageSchedule: null, klassenarbeitTermin: null });
    }
  });

  // AK 7. Rot, wenn der Satz den Tag der Schwelle statt den Vortag nennt oder den Klammerzusatz mitschleppt.
  it("liest die Leiter als Satz", () => {
    const labels: Record<number, string> = { 2: "Selbsteinschätzung", 4: "Freitext (tippen)" };
    expect(leiterText([{ dayNumber: 4, stage: 4 }, { dayNumber: 1, stage: 2 }], (s) => labels[s]))
      .toBe("Selbsteinschätzung bis Tag 3, dann Freitext");
    expect(leiterText(null, (s) => labels[s])).toBeNull();
  });
});

describe("runWizardFinish – Klassenarbeit und Leiter (B-423)", () => {
  const LEITER = [{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 4 }];
  const ARBEIT = { title: "Englisch-Arbeit", topic: "Unit 2", subjectId: 3, scheduledDate: "2026-11-22" };

  // AK 3 + AK 8. Rot, wenn `wizardFinish` das Häkchen ungeprüft in jede Position schreibt (dann trägt die Vokabel-Position
  // `requireTypedTest: true`) oder die Leiter an die Zuordnung hängt.
  it("gibt der Vokabel-Position die Leiter ohne „nur getippt“, der anderen das Häkchen", async () => {
    const s = schreiber();
    await runWizardFinish(newWizardProgress(), auftrag({
      exerciseIds: [11, 12], stageSchedule: LEITER,
      position: { ...POSITION, requireTypedTest: true },
      typeOf: (id) => (id === 11 ? "Vocabulary" : "Matching"),
    }), s.writer);

    expect(s.positionen[0].dto.stageSchedule).toEqual(LEITER);
    expect(s.positionen[0].dto.requireTypedTest).toBe(false);
    expect(s.positionen[1].dto).not.toHaveProperty("stageSchedule");
    expect(s.positionen[1].dto.requireTypedTest).toBe(true);
  });

  // B-552 AK 7. Rot, wenn die Ausnahme nur an der Leiter hängt: dann trüge die Vokabel-Position auf Stufe 2 das Häkchen, und
  // der Server lehnte sie ab. Die Matching-Position behält es (die Stufe 2 der Vokabel-Skala gilt dort nicht).
  it("nimmt das Häkchen bei selbst eingeschätzter Stufe aus der Vokabel-Position", async () => {
    const s = schreiber();
    await runWizardFinish(newWizardProgress(), auftrag({
      exerciseIds: [11, 12],
      position: { ...POSITION, stage: 2, requireTypedTest: true },
      typeOf: (id) => (id === 11 ? "Vocabulary" : "Matching"),
    }), s.writer);
    expect(s.positionen[0].dto.requireTypedTest).toBe(false);
    expect(s.positionen[1].dto.requireTypedTest).toBe(true);
  });

  // B-552, Review-Fund: der Satz für den Vater hängt an derselben Regel wie der Abschluss. Rot, wenn er bei Stufe 2 fehlt
  // (der Vater sähe ein Häkchen, das nicht wirkt), bei Stufe 4, ohne Häkchen oder neben einer Leiter (die hat ihren
  // eigenen Satz) erscheint.
  it("sagt dem Vater, wann das Häkchen bei Vokabeln wegfällt", () => {
    expect(haekchenZeile(true, 2, null)).toMatch(/gilt nicht für Vokabeln/);
    expect(haekchenZeile(true, 4, null)).toBeNull();
    expect(haekchenZeile(false, 2, null)).toBeNull();
    expect(haekchenZeile(true, 2, [{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 4 }])).toBeNull();
  });

  // Gegenprobe zu AK 8: ohne Leiter bleibt das Häkchen auch an der Vokabel-Position. Rot, wenn der Schnitt immer greift.
  it("lässt das Häkchen an Vokabel-Positionen ohne Leiter stehen", async () => {
    const s = schreiber();
    await runWizardFinish(newWizardProgress(), auftrag({ exerciseIds: [11] }), s.writer);
    expect(s.positionen[0].dto.requireTypedTest).toBe(true);
    expect(s.positionen[0].dto).not.toHaveProperty("stageSchedule");
  });

  // AK 4. Rot, wenn die Arbeit ohne Übungen oder je Übung einzeln angelegt wird (Entscheidung 6: ein Aufruf).
  it("legt die Klassenarbeit mit einem Aufruf samt aller Übungen an", async () => {
    const s = schreiber();
    await runWizardFinish(newWizardProgress(), auftrag({ newChild: null, existingChildId: 42, classTest: ARBEIT }), s.writer);
    expect(s.arbeiten).toEqual([{ ...ARBEIT, childId: 42, exerciseIds: [11, 12] }]);
  });

  // AK 5. Rot, wenn ein Fehler der Arbeit als gewöhnlicher Fehler kommt (dann fehlt der Link) oder ein zweiter Anlauf den
  // Plan erneut anlegt (Risiko 3).
  it("meldet die fehlende Arbeit mit Plan-Id, und ein zweiter Anlauf legt nur sie an", async () => {
    const kaputt = schreiber({ bei: "classTest" });
    const progress = newWizardProgress();
    const eingabe = auftrag({ newChild: null, existingChildId: 42, classTest: ARBEIT });

    const fehler = await runWizardFinish(progress, eingabe, kaputt.writer).catch((e: unknown) => e);
    expect(fehler).toBeInstanceOf(KlassenarbeitFehlt);
    expect((fehler as KlassenarbeitFehlt).planId).toBe(201);
    expect((fehler as KlassenarbeitFehlt).childId).toBe(42);

    const heil = schreiber();
    expect(await runWizardFinish(progress, eingabe, heil.writer)).toBe(201);
    expect(heil.plaene).toHaveLength(0);
    expect(heil.positionen).toHaveLength(0);
    expect(heil.arbeiten).toHaveLength(1);
  });

  // AK 6. Rot, wenn ohne Ziel „Klassenarbeit" trotzdem eine Arbeit entsteht.
  it("legt ohne Klassenarbeit-Auftrag keine Arbeit an", async () => {
    const s = schreiber();
    await runWizardFinish(newWizardProgress(), auftrag(), s.writer);
    expect(s.arbeiten).toHaveLength(0);
  });
});

describe("Klassenarbeit – Review B-423", () => {
  // Fund 1. Rot, wenn der zweite Anlauf die Arbeit aus der aktuellen Eingabe baut (`input.classTest`): dann stünde sie am
  // neuen Termin, während der Plan schon am alten endet.
  it("legt die Arbeit beim zweiten Anlauf am Termin des Plans an, nicht an einem geänderten", async () => {
    const progress = newWizardProgress();
    const alt = { title: "Englisch-Arbeit", topic: null, subjectId: 3, scheduledDate: "2026-11-22" };
    const kaputt = schreiber({ bei: "classTest" });
    await runWizardFinish(progress, auftrag({ newChild: null, existingChildId: 42, classTest: alt }), kaputt.writer).catch(() => {});

    const heil = schreiber();
    await runWizardFinish(progress, auftrag({ newChild: null, existingChildId: 42,
      classTest: { ...alt, scheduledDate: "2026-12-01" } }), heil.writer);
    expect(heil.arbeiten[0].scheduledDate).toBe("2026-11-22");
  });

  // Fund 2 (Entscheidung 7). Rot, wenn die Leiter auch bei Stufe ≤ 2 entsteht (`defaultStage > 2` fehlt): dann wäre sie
  // ein Schritt von 2 auf 2 bzw. ein nicht testbarer Abschnitt auf „Nur anzeigen".
  it("baut keine Leiter, wenn die gewählte Stufe nicht über der Selbsteinschätzung liegt", () => {
    for (const stufe of [1, 2]) {
      expect(planVorgaben("Klassenarbeit", { startDate: "2026-11-14", durationDays: 8 }, "2026-11-14", "2026-11-22", stufe, "")
        .stageSchedule).toBeNull();
    }
    expect(planVorgaben("Klassenarbeit", { startDate: "2026-11-14", durationDays: 8 }, "2026-11-14", "2026-11-22", 6, "")
      .stageSchedule).toEqual([{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 6 }]);
  });

  // Fund 2. Rot, wenn der Satz die Stufe pauschal „getippt" nennt oder doppelte Klammern stehen lässt.
  it("nennt im Satz den Namen der zweiten Stufe", () => {
    const labels: Record<number, string> = { 2: "Selbsteinschätzung", 6: "Multiple-Choice (Auswahl)" };
    expect(leiterText([{ dayNumber: 1, stage: 2 }, { dayNumber: 4, stage: 6 }], (s) => labels[s]))
      .toBe("Selbsteinschätzung bis Tag 3, dann Multiple-Choice");
  });

  // Fund 3. Rot, wenn `planVorgaben` den Rohtext nicht liest (dann gilt immer die Vorgabe) bzw. Unlesbares nicht auf die
  // Vorgabe zurückfällt.
  it("liest den Schwellentag aus dem Rohtext und fällt bei Leerem auf die Vorgabe", () => {
    const tag = (text: string) => planVorgaben("Klassenarbeit", { startDate: "2026-11-14", durationDays: 8 }, "2026-11-01",
      "2026-11-22", 4, text).stageSchedule![1].dayNumber;
    expect(tag("12")).toBe(12);
    expect(tag("")).toBe(8);
    expect(tag("1")).toBe(2);
  });
});
