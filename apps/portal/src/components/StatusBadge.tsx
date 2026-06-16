import { Badge, makeStyles } from "@fluentui/react-components";
import { UserStatus, userStatusLabels } from "../api/types";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  pending: { backgroundColor: tokens.color.backgroundAlt, color: tokens.color.warning },
  approved: { backgroundColor: "#E6F4EA", color: tokens.color.success },
  disabled: { backgroundColor: "#FDE7E9", color: tokens.color.danger },
  rejected: { backgroundColor: "#FDE7E9", color: tokens.color.danger },
});

export function StatusBadge({ status }: { status: UserStatus }) {
  const styles = useStyles();
  const classMap = {
    [UserStatus.Pending]: styles.pending,
    [UserStatus.Approved]: styles.approved,
    [UserStatus.Disabled]: styles.disabled,
    [UserStatus.Rejected]: styles.rejected,
  };

  return (
    <Badge appearance="filled" className={classMap[status]}>
      {userStatusLabels[status]}
    </Badge>
  );
}

export function ConsentBadge({ granted }: { granted: boolean }) {
  return (
    <Badge appearance="filled" color={granted ? "success" : "warning"}>
      {granted ? "Admin consent granted" : "Consent pending"}
    </Badge>
  );
}
