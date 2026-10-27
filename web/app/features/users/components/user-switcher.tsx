import { href, useLocation, useSubmit } from "react-router";
import { Badge } from "~/core/components/ui/badge";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "~/core/components/ui/select";
import type { User } from "~/features/users";

export function UserSwitcher({
  currentUser,
  users,
}: {
  currentUser: User;
  users: User[];
}) {
  const submit = useSubmit();
  const location = useLocation();

  return (
    <div className="flex items-center gap-2 text-sm">
      <span className="text-muted-foreground">Acting as</span>
      <Select
        value={currentUser.handle}
        onValueChange={(handle) => {
          void submit(
            { handle, redirectTo: location.pathname + location.search },
            { method: "post", action: href("/switch-user") },
          );
        }}
      >
        <SelectTrigger aria-label="Switch User" className="min-w-36">
          <SelectValue>
            <UserLabel user={currentUser} />
          </SelectValue>
        </SelectTrigger>
        <SelectContent position="popper" align="end">
          {users.map((user) => (
            <SelectItem key={user.handle} value={user.handle}>
              <UserLabel user={user} />
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  );
}

function UserLabel({ user }: { user: User }) {
  return (
    <>
      {`@${user.handle}`}
      {user.isAdmin && <Badge variant="secondary">Admin</Badge>}
    </>
  );
}
