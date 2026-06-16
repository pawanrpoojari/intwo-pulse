import {
  Button,
  Dialog,
  DialogActions,
  DialogBody,
  DialogContent,
  DialogSurface,
  DialogTitle,
  Field,
  Input,
  Spinner,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableHeader,
  TableHeaderCell,
  TableRow,
  Title1,
  makeStyles,
} from "@fluentui/react-components";
import { useState } from "react";
import { Link } from "react-router-dom";
import { useCreateCustomer, useCustomers, useUpdateCustomer } from "../api/hooks";
import type { Customer } from "../api/types";
import { Section, useLayoutStyles } from "../components/layout";
import { tokens } from "../theme/tokens";

const useStyles = makeStyles({
  toolbar: {
    display: "flex",
    justifyContent: "flex-end",
    marginBottom: tokens.spacing.lg,
  },
});

function CustomerFormFields({
  name,
  isActive,
  onNameChange,
  onActiveChange,
}: {
  name: string;
  isActive: boolean;
  onNameChange: (v: string) => void;
  onActiveChange: (v: boolean) => void;
}) {
  return (
    <>
      <Field label="Customer name" required>
        <Input value={name} onChange={(_, d) => onNameChange(d.value)} />
      </Field>
      <Field label="Active" style={{ marginTop: tokens.spacing.md }}>
        <Switch checked={isActive} onChange={(_, d) => onActiveChange(d.checked)} />
      </Field>
    </>
  );
}

export function CustomersPage() {
  const styles = useStyles();
  const layout = useLayoutStyles();
  const { data: customers, isLoading, error } = useCustomers();
  const createCustomer = useCreateCustomer();
  const updateCustomer = useUpdateCustomer();
  const [editCustomer, setEditCustomer] = useState<Customer | null>(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [createName, setCreateName] = useState("");
  const [createActive, setCreateActive] = useState(true);

  return (
    <Section alt>
      <p className={layout.sectionLabel}>Administration</p>
      <Title1>Customers</Title1>
      <p className={layout.subheadline} style={{ marginBottom: tokens.spacing.lg }}>
        Create and manage customer organizations. Each customer can have a Dynamics 365 configuration.
      </p>

      <div className={styles.toolbar}>
        <Button appearance="primary" onClick={() => setCreateOpen(true)}>
          Create customer
        </Button>
      </div>

      {isLoading && <Spinner label="Loading customers…" />}
      {error && <p style={{ color: tokens.color.danger }}>{(error as Error).message}</p>}

      {!isLoading && (customers?.length ?? 0) > 0 && (
        <div style={{ background: tokens.color.background, borderRadius: tokens.radius.lg, boxShadow: tokens.color.cardShadow, overflow: "hidden" }}>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHeaderCell>Name</TableHeaderCell>
                <TableHeaderCell>Active</TableHeaderCell>
                <TableHeaderCell>Created</TableHeaderCell>
                <TableHeaderCell>Actions</TableHeaderCell>
              </TableRow>
            </TableHeader>
            <TableBody>
              {customers!.map((c) => (
                <TableRow key={c.customerId}>
                  <TableCell>
                    <Link
                      to={`/admin/customers/${c.customerId}/dynamics`}
                      style={{ color: tokens.color.accent, fontWeight: 600 }}
                    >
                      {c.name}
                    </Link>
                  </TableCell>
                  <TableCell>{c.isActive ? "Yes" : "No"}</TableCell>
                  <TableCell>{new Date(c.createdUtc).toLocaleDateString()}</TableCell>
                  <TableCell>
                    <div style={{ display: "flex", gap: tokens.spacing.sm }}>
                      <Button size="small" appearance="subtle" onClick={() => setEditCustomer(c)}>
                        Edit
                      </Button>
                      <Link to={`/admin/customers/${c.customerId}/dynamics`}>
                        <Button size="small" appearance="primary">
                          Dynamics config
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

      <Dialog open={createOpen} onOpenChange={(_, d) => setCreateOpen(d.open)}>
        <DialogSurface>
          <DialogBody>
            <DialogTitle>Create customer</DialogTitle>
            <DialogContent>
              <CustomerFormFields
                name={createName}
                isActive={createActive}
                onNameChange={setCreateName}
                onActiveChange={setCreateActive}
              />
            </DialogContent>
            <DialogActions>
              <Button appearance="secondary" onClick={() => setCreateOpen(false)}>
                Cancel
              </Button>
              <Button
                appearance="primary"
                disabled={!createName.trim() || createCustomer.isPending}
                onClick={() => {
                  void createCustomer
                    .mutateAsync({ name: createName.trim(), isActive: createActive })
                    .then(() => {
                      setCreateOpen(false);
                      setCreateName("");
                    });
                }}
              >
                Save
              </Button>
            </DialogActions>
          </DialogBody>
        </DialogSurface>
      </Dialog>

      {editCustomer && (
        <EditCustomerDialog
          customer={editCustomer}
          isPending={updateCustomer.isPending}
          onClose={() => setEditCustomer(null)}
          onSave={(name, isActive) =>
            updateCustomer
              .mutateAsync({ customerId: editCustomer.customerId, name, isActive })
              .then(() => setEditCustomer(null))
          }
        />
      )}
    </Section>
  );
}

function EditCustomerDialog({
  customer,
  isPending,
  onClose,
  onSave,
}: {
  customer: Customer;
  isPending: boolean;
  onClose: () => void;
  onSave: (name: string, isActive: boolean) => Promise<unknown>;
}) {
  const [name, setName] = useState(customer.name);
  const [isActive, setIsActive] = useState(customer.isActive);

  return (
    <Dialog open onOpenChange={(_, d) => !d.open && onClose()}>
      <DialogSurface>
        <DialogBody>
          <DialogTitle>Edit customer</DialogTitle>
          <DialogContent>
            <CustomerFormFields
              name={name}
              isActive={isActive}
              onNameChange={setName}
              onActiveChange={setIsActive}
            />
          </DialogContent>
          <DialogActions>
            <Button appearance="secondary" onClick={onClose}>
              Cancel
            </Button>
            <Button
              appearance="primary"
              disabled={!name.trim() || isPending}
              onClick={() => void onSave(name.trim(), isActive)}
            >
              Save
            </Button>
          </DialogActions>
        </DialogBody>
      </DialogSurface>
    </Dialog>
  );
}
