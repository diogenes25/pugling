import { Fragment } from "react";
import { Link, Outlet, matchPath, useLocation, useNavigate, useParams } from "react-router-dom";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { SECTION_PARAM, activeSection } from "../components/SectionTabs";
import { CHILD_TABS } from "./VaterKind";
import type { ChildResponse } from "../lib/types";

/** Pages of the frame that are routes of their own; the hub tabs below them live on the hub route as `?bereich=`. */
const LEARN_PAGES = [
  { segment: "lernstand", label: "📈 Lernstand" },
  { segment: "auswertung", label: "🔎 Auswertung" },
  { segment: "ziele", label: "🎯 Ziele" },
] as const;

/**
 * The fixed frame around every page of one child (`/vater/kind/:childId/…`): child switcher plus a single row of
 * tabs. Before, the row existed only on the hub, so Lernstand/Auswertung/Ziele dead-ended in a "back" button and
 * switching children meant a detour through the child list.
 *
 * Switching the child swaps only the id in the path, so the open tab survives (Auswertung of Friedrich becomes
 * Auswertung of Theodor). The outlet is keyed by child: pages hold per-child state in local hooks, and a stale
 * form value of the previous child must never leak into the next one.
 */
export function VaterKindRahmen() {
  const childId = Number(useParams().childId);
  const { pathname, search } = useLocation();
  const navigate = useNavigate();
  const children = useAsync<ChildResponse[]>(() => api.children(), []);
  const list = children.data ?? [];
  const name = list.find((c) => c.id === childId)?.name ?? "Kind";

  const base = `/vater/kind/${childId}`;
  const onHub = matchPath({ path: base, end: true }, pathname) !== null;
  const hubTab = onHub ? activeSection(CHILD_TABS, new URLSearchParams(search).get(SECTION_PARAM)) : null;

  const switchChild = (id: number) => {
    // Replace only the id: sub-page and (for the hub) the `?bereich=` tab stay.
    navigate(`${pathname.replace(`/kind/${childId}`, `/kind/${id}`)}${search}`);
  };

  const links: [string, string][] = [
    [`/vater/plaene?childId=${childId}`, "🗂️ Lehrpläne"],
    [`/vater/class-tests?childId=${childId}`, "📝 Klassenarbeiten"],
    [`/vater/rewards?childId=${childId}`, "🏆 Belohnungen"],
    [`/vater/shop?childId=${childId}`, "🛒 Shop"],
    [`/vater/konto?childId=${childId}`, "💰 Kontostand"],
  ];

  return (
    <>
      <div className="row" style={{ marginBottom: 8, flexWrap: "wrap", gap: 8 }}>
        <label className="row" style={{ gap: 8, margin: 0 }}>
          <span className="muted">Kind</span>
          {/* The current child stays an option even before the list has loaded or if it fails to. */}
          <select value={childId} onChange={(e) => switchChild(Number(e.target.value))} style={{ width: "auto" }}>
            {!list.some((c) => c.id === childId) && <option value={childId}>{name}</option>}
            {list.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </label>
        <Link to="/vater/kinder" className="btn ghost small"
          style={{ width: "auto", textDecoration: "none", textAlign: "center" }}>Alle Kinder</Link>
      </div>

      <nav className="section-tabs" aria-label={`Bereiche von ${name}`}>
        {LEARN_PAGES.map((p) => {
          const current = pathname === `${base}/${p.segment}`;
          return (
            <Link key={p.segment} to={`${base}/${p.segment}`}
              className={`section-tab${current ? " active" : ""}`} aria-current={current ? "page" : undefined}>
              {p.label}
            </Link>
          );
        })}
        {CHILD_TABS.map((t) => {
          const current = hubTab === t.key;
          return (
            <Link key={t.key} to={`${base}?${SECTION_PARAM}=${t.key}`}
              className={`section-tab${current ? " active" : ""}`} aria-current={current ? "page" : undefined}>
              {t.label}
            </Link>
          );
        })}
      </nav>
      {/* Quiet links out of the frame: these pages belong to other perspectives and take the child as `?childId=`. */}
      <nav className="child-links" aria-label={`Weitere Bereiche für ${name}`} style={{ marginTop: 6, marginBottom: 8 }}>
        <span className="muted" aria-hidden="true">Für {name}:</span>
        {links.map(([to, label]) => <Link key={to} to={to}>{label}</Link>)}
      </nav>

      <Fragment key={childId}><Outlet /></Fragment>
    </>
  );
}
