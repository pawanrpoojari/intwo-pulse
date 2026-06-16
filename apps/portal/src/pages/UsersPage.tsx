import {
  Button,
  Dropdown,
  Option,
  Spinner,
  Table,
  TableBody,
  TableCell,
  TableHeader,
  TableHeaderCell,
  TableRow,
  Title1,
  makeStyles,
} from "@fluentui/react-components";
import { useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { userStatusLabels, UserStatus } from "../api/types";
import { useApproveUser, useDisableUser, useUsers } from "../api/hooks";
import { StatusBadge } from "../components/StatusBadge";
import { Section, useLayoutStyles } from "../components/layout";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  toolbar: {
    display: "flex",
    justifyContent: "space-between",
    alignItems: "center",
    marginBottom: tokens.spacing.lg,
    flexWrap: "wrap",
    gap: tokens.spacing.md,
  },
  filter: { minWidth: "200px" },
  actions: { display: "flex", gap: tokens.spacing.sm },
});

const statusOptions = [
  { value: "", label: "All statuses" },
  ...Object.entries(userStatusLabels).map(([value, label]) => ({
    value,
    label,
  })),
];

export function UsersPage() {
  const styles = useStyles();
  const layout = useLayoutStyles();
  const [statusFilter, setStatusFilter] = useState<string>("");
  const statusParam =
    statusFilter === "" ? undefined : userStatusLabels[Number(statusFilter) as UserStatus];

  const { data: users, isLoading, error } = useUsers(statusParam);
  const approve = useApproveUser();
  const disable = useDisableUser();

  const rows = useMemo(() => users ?? [], [users]);

  return (
    <Section alt>
      <p className={layout.sectionLabel}>Administration</p>
      <Title1>Users</Title1>
      <p className={layout.subheadline} style={{ marginBottom: tokens.spacing.lg }}>
        Review registrations, approve access, and open a user to assign customers and features.
      </p>

      <div className={styles.toolbar}>
        <Dropdown
          className={styles.filter}
          placeholder="Filter by status"
          value={statusOptions.find((o) => o.value === statusFilter)?.label ?? "All statuses"}
          selectedOptions={statusFilter ? [statusFilter] : []}
          onOptionSelect={(_, data) => setStatusFilter(data.optionValue ?? "")}
        >
          {statusOptions.map((o) => (
            <Option key={o.value} value={o.value}>
              {o.label}
            </Option>
          ))}
        </Dropdown>
      </div>

      {isLoading && <Spinner label="Loading users…" />}
      {error && <p style={{ color: tokens.color.danger }}>{(error as Error).message}</p>}

      {!isLoading && rows.length > 0 && (
        <div style={{ background: tokens.color.background, borderRadius: tokens.radius.lg, boxShadow: tokens.color.cardShadow, overflow: "hidden" }}>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHeaderCell>Email</TableHeaderCell>
                <TableHeaderCell>Name</TableHeaderCell>
                <TableHeaderCell>Status</TableHeaderCell>
                <TableHeaderCell>Customer</TableHeaderCell>
                <TableHeaderCell>Actions</TableHeaderCell>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map((user) => (
                <TableRow key={user.userId}>
                  <TableCell>
                    <Link to={`/admin/users/${user.userId}`} style={{ color: tokens.color.accent }}>
                      {user.email}
                    </Link>
                  </TableCell>
                  <TableCell>{user.displayName ?? "—"}</TableCell>
                  <TableCell>
                    <StatusBadge status={user.status} />
                  </TableCell>
                  <TableCell>{user.customerName ?? "—"}</TableCell>
                  <TableCell>
                    <div className={styles.actions}>
                      {user.status !== UserStatus.Approved && (
                        <Button
                          size="small"
                          appearance="primary"
                          disabled={approve.isPending}
                          onClick={() => approve.mutate(user.userId)}
                        >
                          Approve
                        </Button>
                      )}
                      {user.status !== UserStatus.Disabled && (
                        <Button
                          size="small"
                          appearance="secondary"
                          disabled={disable.isPending}
                          onClick={() => disable.mutate(user.userId)}
                        >
                          Disable
                        </Button>
                      )}
                      <Link to={`/admin/users/${user.userId}`}>
                        <Button size="small" appearance="subtle">
                          Open
                        </Button>
                      </Link>
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      {!isLoading && rows.length === 0 && (
        <p style={{ color: tokens.color.textMuted }}>No users found.</p>
      )}
    </Section>
  );
}
