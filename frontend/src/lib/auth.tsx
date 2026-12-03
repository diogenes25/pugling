import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import {
  forgetEndedImpersonation, restoreImpersonation, setImpersonationExpiredHandler, setToken, setUnauthorizedHandler, writeImpersonation,
  type Impersonation,
} from "./api";
import type { LoginResponse, Role } from "./types";

interface Session {
  token: string;
  role: Role;
  id: number;
  name: string;
  expiresAt: string;
}

interface AuthContextValue {
  session: Session | null;
  /**
   * Übernimmt die Anmeldung. Gibt `false` zurück, wenn der Server eine Rolle liefert, die diese App nicht
   * kennt – der Aufrufer **muss** das melden, sonst sieht ein gültiger Login wie „nichts passiert" aus.
   */
  signIn: (login: LoginResponse) => boolean;
  signOut: () => void;
  /** Die laufende Ansicht als Kind dieses Tabs (B-1442), sonst `null`. */
  impersonation: Impersonation | null;
  /**
   * Das Kind, dessen Ansicht gerade **abgelaufen** ist (Server-401 oder Uhr) – die Arcade schickt den Vater dann zur
   * Kind-Seite zurück statt auf das Login des Kindes. `null`, solange nichts abgelaufen ist.
   */
  impersonationExpired: number | null;
  startImpersonation: (login: LoginResponse) => void;
  /** Beendet die Ansicht; die Vater-Sitzung bleibt angemeldet. */
  endImpersonation: () => void;
  /** Die Rückkehr nach einer abgelaufenen Ansicht ist erfolgt – sonst führte jeder spätere Besuch der Arcade zurück. */
  consumeImpersonationExpired: () => void;
}

const SESSION_KEY = "pugling.session";
const AuthContext = createContext<AuthContextValue | null>(null);

/**
 * Ist die Rolle eine, die diese Oberfläche kennt? Nötig an **zwei** Stellen, und aus zwei Gründen: aus dem
 * `localStorage` kommt eine womöglich veraltete Sitzung, und aus dem Login kommt laut Vertrag ein nackter
 * `string` (`LoginResponse.Role` ist im Backend kein Enum, sondern eine Konstante). Statt zu casten wird
 * geprüft – eine unbekannte Rolle führt zum Re-Login, nicht zu einer Sitzung ohne Zuhause.
 */
function isRole(value: string): value is Role {
  return value === "Supervisor" || value === "Creator" || value === "Student";
}

function load(): Session | null {
  try {
    const raw = localStorage.getItem(SESSION_KEY);
    if (!raw) return null;
    const s = JSON.parse(raw) as Session;
    // Abgelaufene Tokens gar nicht erst annehmen.
    if (new Date(s.expiresAt).getTime() < Date.now()) return null;
    // Sessions mit einer nicht mehr gültigen Rolle (z. B. altes "Vater"/"Sohn" vor der Ebenen-Umstellung)
    // verwerfen → sauberer Re-Login, statt den Nutzer an einem Guard in den falschen Login zu werfen.
    if (!isRole(s.role)) return null;
    return s;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(load);
  const [impersonation, setImpersonation] = useState<Impersonation | null>(restoreImpersonation);
  const [impersonationExpired, setImpersonationExpired] = useState<number | null>(null);

  useEffect(() => {
    setToken(session?.token ?? null);
  }, [session]);

  /*
   * Ein 401 auf einer beliebigen Anfrage heißt: das Token gilt nicht mehr (abgelaufen, Konto geändert).
   * Die Sitzung hier zu beenden ist die einzige Stelle, die das zentral kann – sonst müsste jedes Panel
   * den Fall selbst behandeln, und der Nutzer bliebe auf einer Seite voller Fehlermeldungen sitzen.
   */
  useEffect(() => {
    setUnauthorizedHandler(() => {
      localStorage.removeItem(SESSION_KEY);
      setToken(null);
      setSession(null);
    });
    return () => setUnauthorizedHandler(null);
  }, []);

  /*
   * Das Ende einer Ansicht als Kind – durch ein 401 des Servers oder durch die eigene Uhr, je nachdem, was zuerst
   * kommt. Die Uhr ist nötig, weil ein offener Bildschirm ohne Anfrage sonst über die Stunde hinaus „das Kind" bliebe.
   */
  useEffect(() => {
    const expire = () => {
      writeImpersonation(null);
      if (impersonation) setImpersonationExpired(impersonation.childId);
      setImpersonation(null);
    };
    setImpersonationExpiredHandler(expire);
    if (!impersonation) return () => setImpersonationExpiredHandler(null);
    const timer = window.setTimeout(expire, Math.max(0, new Date(impersonation.expiresAt).getTime() - Date.now()));
    return () => { window.clearTimeout(timer); setImpersonationExpiredHandler(null); };
  }, [impersonation]);

  /*
   * Eine Ansicht gehört zur Sitzung, die sie gestartet hat. Überlebte sie Ab- oder Anmeldung, spielte das Kind, das sich
   * danach im selben Tab anmeldet, bis zu einer Stunde unter dem Ansicht-Token – und nichts davon zählte.
   */
  const dropImpersonation = () => {
    writeImpersonation(null);
    forgetEndedImpersonation();
    setImpersonationExpired(null);
    setImpersonation(null);
  };

  const value = useMemo<AuthContextValue>(() => ({
    session,
    signIn: (login) => {
      if (!isRole(login.role)) return false;
      const s: Session = {
        token: login.token, role: login.role, id: login.id, name: login.name, expiresAt: login.expiresAt,
      };
      localStorage.setItem(SESSION_KEY, JSON.stringify(s));
      dropImpersonation();
      setToken(s.token);
      setSession(s);
      return true;
    },
    signOut: () => {
      localStorage.removeItem(SESSION_KEY);
      dropImpersonation();
      setToken(null);
      setSession(null);
    },
    impersonation,
    impersonationExpired,
    startImpersonation: (login) => {
      const imp: Impersonation = { token: login.token, childId: login.id, name: login.name, expiresAt: login.expiresAt };
      writeImpersonation(imp);
      setImpersonationExpired(null);
      setImpersonation(imp);
    },
    endImpersonation: () => {
      writeImpersonation(null);
      setImpersonationExpired(null);
      setImpersonation(null);
    },
    consumeImpersonationExpired: () => setImpersonationExpired(null),
  }), [session, impersonation, impersonationExpired]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth muss innerhalb von <AuthProvider> genutzt werden.");
  return ctx;
}
