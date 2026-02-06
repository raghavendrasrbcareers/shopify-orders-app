import React, { useEffect, useState } from "react";

export default function OrdersTable() {
  const [openGroups, setOpenGroups] = useState({});
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(true);

  const [selectedPayload, setSelectedPayload] = useState("");
  const [showPanel, setShowPanel] = useState(false);

  const toggleGroup = (orderNumber) => {
    setOpenGroups((prev) => ({
      ...prev,
      [orderNumber]: !prev[orderNumber],
    }));
  };

  const grouped = orders.reduce((acc, order) => {
    if (!acc[order.OrderNumber]) {
      acc[order.OrderNumber] = [];
    }
    acc[order.OrderNumber].push(order);
    return acc;
  }, {});

  const prettyPrintJson = (text) => {
  try {
    const obj = JSON.parse(text);
    return JSON.stringify(obj, null, 2); // 2-space indentation
  } catch {
    return text; // fallback if not valid JSON
  }
};

  useEffect(() => {
    fetch(
      "https://shopifywebhookapi-hwbacebnbgepc5ct.centralindia-01.azurewebsites.net/api/orders?page=1&pageSize=1000"
    )
      .then((res) => res.json())
      .then((data) => {
        setOrders(data.data || data);
        setLoading(false);
      })
      .catch((err) => {
        console.error("Error loading orders:", err);
        setLoading(false);
      });
  }, []);

  const loadPayload = async (id) => {
    try {
      setShowPanel(true);
      setSelectedPayload("Loading...");

      const res = await fetch(
        `https://shopifywebhookapi-hwbacebnbgepc5ct.centralindia-01.azurewebsites.net/api/orders/${id}/payload`
      );

      const data = await res.text();
      setSelectedPayload(prettyPrintJson(data));
    } catch (err) {
      console.error(err);
      setSelectedPayload("Failed to load payload");
    }
  };

  return (
    <>
      {loading && <p>Loading orders...</p>}

      {!loading && (
        <table border="1" cellPadding="8" style={{ width: "100%" }}>
          <thead>
            <tr>
              <th>Order Number</th>
              <th>Total Price</th>
              <th>Customer First Name</th>
              <th>Customer Last Name</th>
              <th>Financial Status</th>
              <th>Products Count</th>
              <th>Created At</th>
            </tr>
          </thead>

          <tbody>
            {Object.entries(grouped).map(([OrderNumber, rows]) => (
              <React.Fragment key={OrderNumber}>
                <tr
                  style={{ background: "#f2f2f2", cursor: "pointer" }}
                  onClick={() => toggleGroup(OrderNumber)}
                >
                  <td colSpan="7">
                    {openGroups[OrderNumber] ? "▼" : "▶"} Order #{OrderNumber} (
                    {rows.length} records)
                  </td>
                </tr>

                {openGroups[OrderNumber] &&
                  rows.map((row) => (
                    <tr
                      key={row.Id}
                      style={{ cursor: "pointer" }}
                      onClick={() => loadPayload(row.Id)}
                    >
                      <td>{row.OrderNumber}</td>
                      <td>{row.TotalPrice}</td>
                      <td>{row.CustomerFirstName}</td>
                      <td>{row.CustomerLastName}</td>
                      <td>{row.FinancialStatus}</td>
                      <td>{row.ProductsCount}</td>
                      <td>{row.CreatedAt}</td>
                    </tr>
                  ))}
              </React.Fragment>
            ))}
          </tbody>
        </table>
      )}

      {/* BACKDROP */}
      {showPanel && (
        <div
          onClick={() => setShowPanel(false)}
          style={{
            position: "fixed",
            top: 0,
            left: 0,
            width: "100vw",
            height: "100vh",
            background: "rgba(0,0,0,0.3)",
            zIndex: 998,
          }}
        />
      )}

      {/* RIGHT OVERLAY PANEL */}
      <div
        style={{
          position: "fixed",
          top: 0,
          right: showPanel ? "0" : "-45%",
          width: "45%",
          height: "100vh",
          background: "#fff",
          borderLeft: "1px solid #ddd",
          padding: "16px",
          overflowY: "auto",
          transition: "right 0.3s ease",
          zIndex: 999,
          boxShadow: "-2px 0 10px rgba(0,0,0,0.15)",
        }}
      >
        <button onClick={() => setShowPanel(false)}>Close</button>

        <h3>Payload JSON</h3>

        <pre
        style={{
            whiteSpace: "pre-wrap",
            fontSize: "13px",
            background: "#0d1117",
            color: "#c9d1d9",
            padding: "16px",
            borderRadius: "6px",
            lineHeight: "1.5",
            overflowX: "auto",
        }}
        >
            {selectedPayload}
        </pre>
      </div>
    </>
  );
}
