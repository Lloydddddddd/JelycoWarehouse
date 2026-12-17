import { useEffect, useState } from "react";

import PageHeader from "../components/PageHeader";
import DataTable from "../components/common/DataTable";
import Modal from "../components/common/Modal";
import Toast from "../components/common/Toast";
import SearchBar from "../components/common/SearchBar";
import Button from "../components/ui/Button";

import SupplierDeliveryForm from "../components/supplierDeliveries/SupplierDeliveryForm";
import SupplierDeliveryDetails from "../components/supplierDeliveries/SupplierDeliveryDetails";

import {
  getSupplierDeliveries,
  getSupplierDelivery,
  createSupplierDelivery,
  voidSupplierDelivery,
} from "../services/supplierDeliveryService";

import type { SupplierDelivery } from "../models/SupplierDelivery";
import type { CreateSupplierDeliveryRequest } from "../models/CreateSupplierDeliveryRequest";

export default function SupplierDeliveriesPage() {
  const [deliveries, setDeliveries] = useState<SupplierDelivery[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState("");

  const [showModal, setShowModal] = useState(false);
  const [selectedDelivery, setSelectedDelivery] =
    useState<SupplierDelivery | null>(null);
  const [showDetails, setShowDetails] = useState(false);

  // Void state
  const [voidingDelivery, setVoidingDelivery] =
    useState<SupplierDelivery | null>(null);
  const [voidReason, setVoidReason] = useState("");
  const [voidLoading, setVoidLoading] = useState(false);

  const [toastMessage, setToastMessage] = useState("");
  const [toastType, setToastType] = useState<"success" | "error">("success");

  async function loadDeliveries() {
    try {
      const result = await getSupplierDeliveries();
      setDeliveries(result);
    } catch (error) {
      console.error(error);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadDeliveries();
  }, []);

  function showToast(message: string, type: "success" | "error") {
    setToastMessage(message);
    setToastType(type);
    setTimeout(() => setToastMessage(""), 3000);
  }

  async function handleCreate(delivery: CreateSupplierDeliveryRequest) {
    try {
      await createSupplierDelivery(delivery);
      await loadDeliveries();
      setShowModal(false);
      showToast("Supplier delivery added successfully!", "success");
    } catch (error) {
      console.error(error);
      const message =
        error instanceof Error
          ? error.message
          : "Failed to create supplier delivery.";
      showToast(message, "error");
    }
  }

  async function handleView(id: number) {
    try {
      const delivery = await getSupplierDelivery(id);
      setSelectedDelivery(delivery);
      setShowDetails(true);
    } catch (error) {
      console.error(error);
      showToast("Failed to load supplier delivery.", "error");
    }
  }

  async function handleVoid() {
    if (!voidingDelivery || !voidReason.trim()) return;

    try {
      setVoidLoading(true);
      await voidSupplierDelivery(voidingDelivery.id, voidReason.trim());
      await loadDeliveries();
      setVoidingDelivery(null);
      setVoidReason("");
      showToast("Delivery voided successfully.", "success");
    } catch (error) {
      console.error(error);
      showToast(
        error instanceof Error ? error.message : "Failed to void delivery.",
        "error"
      );
    } finally {
      setVoidLoading(false);
    }
  }

  const filteredDeliveries = deliveries.filter((delivery) => {
    const searchText = search.toLowerCase();
    return (
      delivery.supplierName.toLowerCase().includes(searchText) ||
      delivery.deliveryReference.toLowerCase().includes(searchText)
    );
  });

  if (loading) {
    return <p>Loading supplier deliveries...</p>;
  }

  return (
    <>
      <PageHeader
        title="Supplier Deliveries"
        subtitle="Manage warehouse deliveries"
      />

      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          marginBottom: "20px",
        }}
      >
        <SearchBar
          value={search}
          onChange={setSearch}
          placeholder="Search deliveries..."
        />

        <Button onClick={() => setShowModal(true)}>+ Add Delivery</Button>
      </div>

      {/* Add Delivery Modal */}
      <Modal
        open={showModal}
        title="Add Supplier Delivery"
        onClose={() => setShowModal(false)}
      >
        <SupplierDeliveryForm onSubmit={handleCreate} />
      </Modal>

      {/* Details Modal */}
      <Modal
        open={showDetails}
        title="Supplier Delivery Details"
        onClose={() => {
          setShowDetails(false);
          setSelectedDelivery(null);
        }}
      >
        {selectedDelivery && (
          <SupplierDeliveryDetails delivery={selectedDelivery} />
        )}
      </Modal>

      {/* Void Modal */}
      <Modal
        open={voidingDelivery !== null}
        title="Void Delivery"
        onClose={() => {
          setVoidingDelivery(null);
          setVoidReason("");
        }}
      >
        <p style={{ marginBottom: 12 }}>
          This will reverse the stock change for{" "}
          <strong>{voidingDelivery?.deliveryReference}</strong>. Please provide
          a reason:
        </p>

        <textarea
          value={voidReason}
          onChange={(e) => setVoidReason(e.target.value)}
          rows={4}
          placeholder="Reason for voiding..."
          style={{
            width: "100%",
            padding: "10px",
            borderRadius: 6,
            border: "1px solid #d1d5db",
            marginBottom: 20,
            resize: "vertical",
          }}
        />

        <div
          style={{
            display: "flex",
            justifyContent: "flex-end",
            gap: 12,
          }}
        >
          <Button
            variant="secondary"
            onClick={() => {
              setVoidingDelivery(null);
              setVoidReason("");
            }}
          >
            Cancel
          </Button>
          <Button
            variant="danger"
            disabled={!voidReason.trim() || voidLoading}
            onClick={handleVoid}
          >
            {voidLoading ? "Voiding..." : "Void Delivery"}
          </Button>
        </div>
      </Modal>

      <DataTable
        columns={[
          {
            header: "Reference",
            accessor: "deliveryReference",
            sortable: true,
          },
          {
            header: "Supplier",
            accessor: "supplierName",
            sortable: true,
          },
          {
            header: "Date",
            render: (delivery) =>
              new Date(delivery.deliveryDate).toLocaleDateString("en-PH", {
                year: "numeric",
                month: "short",
                day: "numeric",
              }),
            sortable: true,
          },
          {
            header: "Grand Total",
            render: (delivery) =>
              delivery.grandTotal.toLocaleString("en-PH", {
                style: "currency",
                currency: "PHP",
              }),
          },
          {
            header: "Status",
            render: (delivery) => (
              <span
                style={{
                  color: delivery.isVoided ? "#dc2626" : "#16a34a",
                  fontWeight: 600,
                }}
              >
                {delivery.isVoided ? "● Voided" : "● Active"}
              </span>
            ),
          },
          {
            header: "Actions",
            render: (delivery) => (
              <div style={{ display: "flex", gap: 8 }}>
                <Button onClick={() => handleView(delivery.id)}>View</Button>

                {!delivery.isVoided && (
                  <Button
                    variant="danger"
                    onClick={() => setVoidingDelivery(delivery)}
                  >
                    Void
                  </Button>
                )}
              </div>
            ),
          },
        ]}
        data={filteredDeliveries}
        rowKey={(delivery) => delivery.id}
      />

      <Toast
        visible={toastMessage !== ""}
        message={toastMessage}
        type={toastType}
      />
    </>
  );
}