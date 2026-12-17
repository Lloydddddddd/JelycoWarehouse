import { useEffect, useState } from "react";

import PageHeader from "../components/PageHeader";
import DataTable from "../components/common/DataTable";
import Modal from "../components/common/Modal";
import Toast from "../components/common/Toast";
import SearchBar from "../components/common/SearchBar";
import Button from "../components/ui/Button";

import WarehouseReleaseForm from "../components/warehouseReleases/WarehouseReleaseForm";
import WarehouseReleaseDetails from "../components/warehouseReleases/WarehouseReleaseDetails";

import {
  getWarehouseReleases,
  getWarehouseRelease,
  createWarehouseRelease,
  voidWarehouseRelease,
} from "../services/warehouseReleaseService";

import type { WarehouseRelease } from "../models/WarehouseRelease";
import type { CreateWarehouseReleaseRequest } from "../models/CreateWarehouseReleaseRequest";

export default function WarehouseReleasesPage() {
  const [releases, setReleases] = useState<WarehouseRelease[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState("");

  const [showModal, setShowModal] = useState(false);
  const [selectedRelease, setSelectedRelease] =
    useState<WarehouseRelease | null>(null);
  const [showDetails, setShowDetails] = useState(false);

  // Void state
  const [voidingRelease, setVoidingRelease] =
    useState<WarehouseRelease | null>(null);
  const [voidReason, setVoidReason] = useState("");
  const [voidLoading, setVoidLoading] = useState(false);

  const [toastMessage, setToastMessage] = useState("");
  const [toastType, setToastType] = useState<"success" | "error">("success");

  function showToast(message: string, type: "success" | "error") {
    setToastMessage(message);
    setToastType(type);
    setTimeout(() => setToastMessage(""), 3000);
  }

  async function loadReleases() {
    try {
      const result = await getWarehouseReleases();
      setReleases(result);
    } catch (error) {
      console.error(error);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadReleases();
  }, []);

  async function handleCreate(release: CreateWarehouseReleaseRequest) {
    try {
      await createWarehouseRelease(release);
      await loadReleases();
      setShowModal(false);
      showToast("Warehouse release created successfully!", "success");
    } catch (error) {
      console.error(error);
      showToast(
        error instanceof Error
          ? error.message
          : "Failed to create warehouse release.",
        "error"
      );
    }
  }

  async function handleView(id: number) {
    try {
      const release = await getWarehouseRelease(id);
      setSelectedRelease(release);
      setShowDetails(true);
    } catch (error) {
      console.error(error);
      showToast("Failed to load warehouse release.", "error");
    }
  }

  async function handleVoid() {
    if (!voidingRelease || !voidReason.trim()) return;

    try {
      setVoidLoading(true);
      await voidWarehouseRelease(voidingRelease.id, voidReason.trim());
      await loadReleases();
      setVoidingRelease(null);
      setVoidReason("");
      showToast("Release voided successfully.", "success");
    } catch (error) {
      console.error(error);
      showToast(
        error instanceof Error ? error.message : "Failed to void release.",
        "error"
      );
    } finally {
      setVoidLoading(false);
    }
  }

  const filteredReleases = releases.filter((release) => {
    const searchText = search.toLowerCase();
    return (
      release.releaseReference.toLowerCase().includes(searchText) ||
      release.destination.toLowerCase().includes(searchText)
    );
  });

  if (loading) {
    return <p>Loading warehouse releases...</p>;
  }

  return (
    <>
      <PageHeader
        title="Warehouse Releases"
        subtitle="Manage stock released from the warehouse"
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
          placeholder="Search releases..."
        />

        <Button onClick={() => setShowModal(true)}>+ Add Release</Button>
      </div>

      {/* Add Release Modal */}
      <Modal
        open={showModal}
        title="Add Warehouse Release"
        onClose={() => setShowModal(false)}
      >
        <WarehouseReleaseForm onSubmit={handleCreate} />
      </Modal>

      {/* Details Modal */}
      <Modal
        open={showDetails}
        title="Warehouse Release Details"
        onClose={() => {
          setShowDetails(false);
          setSelectedRelease(null);
        }}
      >
        {selectedRelease && (
          <WarehouseReleaseDetails release={selectedRelease} />
        )}
      </Modal>

      {/* Void Modal */}
      <Modal
        open={voidingRelease !== null}
        title="Void Release"
        onClose={() => {
          setVoidingRelease(null);
          setVoidReason("");
        }}
      >
        <p style={{ marginBottom: 12 }}>
          This will reverse the stock change for{" "}
          <strong>{voidingRelease?.releaseReference}</strong>. Please provide a
          reason:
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
              setVoidingRelease(null);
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
            {voidLoading ? "Voiding..." : "Void Release"}
          </Button>
        </div>
      </Modal>

      <DataTable
        columns={[
          {
            header: "Reference",
            accessor: "releaseReference",
            sortable: true,
          },
          {
            header: "Destination",
            accessor: "destination",
            sortable: true,
          },
          {
            header: "Date",
            render: (release) =>
              new Date(release.releaseDate).toLocaleDateString("en-PH", {
                year: "numeric",
                month: "short",
                day: "numeric",
              }),
            sortable: true,
          },
          {
            header: "Grand Total",
            render: (release) =>
              release.grandTotal.toLocaleString("en-PH", {
                style: "currency",
                currency: "PHP",
              }),
          },
          {
            header: "Status",
            render: (release) => (
              <span
                style={{
                  color: release.isVoided ? "#dc2626" : "#16a34a",
                  fontWeight: 600,
                }}
              >
                {release.isVoided ? "● Voided" : "● Active"}
              </span>
            ),
          },
          {
            header: "Actions",
            render: (release) => (
              <div style={{ display: "flex", gap: 8 }}>
                <Button onClick={() => handleView(release.id)}>View</Button>

                {!release.isVoided && (
                  <Button
                    variant="danger"
                    onClick={() => setVoidingRelease(release)}
                  >
                    Void
                  </Button>
                )}
              </div>
            ),
          },
        ]}
        data={filteredReleases}
        rowKey={(release) => release.id}
      />

      <Toast
        visible={toastMessage !== ""}
        message={toastMessage}
        type={toastType}
      />
    </>
  );
}