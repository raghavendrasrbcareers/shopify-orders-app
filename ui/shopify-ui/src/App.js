import React from "react";
import OrdersTable from "./OrdersTable";

function App() {
  return (
    <div style={{ padding: "30px", fontFamily: "Arial" }}>
      <h2>Shopify Orders Dashboard</h2>
      <OrdersTable />
    </div>
  );
}

export default App;
