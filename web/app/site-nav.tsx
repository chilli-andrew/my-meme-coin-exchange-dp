import { href, Link, NavLink } from "react-router";

/**
 * The header's links. Admin shows only to an Admin; the API refuses anyone
 * else anyway, so hiding it is a courtesy, not the check.
 */
export function SiteNav({ isAdmin }: { isAdmin: boolean }) {
  return (
    <nav className="flex items-center gap-6 text-sm">
      <Link to={href("/")} className="text-base font-semibold">
        Andrew's Meme Coin Exchange
      </Link>
      <NavLink to={href("/")} end className={navLinkClassName}>
        Exchange
      </NavLink>
      <NavLink to={href("/portfolio")} className={navLinkClassName}>
        Portfolio
      </NavLink>
      <NavLink to={href("/orders")} className={navLinkClassName}>
        Your Orders
      </NavLink>
      <NavLink to={href("/coins/new")} className={navLinkClassName}>
        Create Coin
      </NavLink>
      {isAdmin && (
        <NavLink to={href("/admin")} className={navLinkClassName}>
          Admin
        </NavLink>
      )}
    </nav>
  );
}

function navLinkClassName({ isActive }: { isActive: boolean }) {
  return isActive
    ? "text-foreground"
    : "text-muted-foreground hover:text-foreground";
}
