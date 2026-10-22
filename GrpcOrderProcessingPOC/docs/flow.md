```mermaid
flowchart TD
    A["New requirement arrives"] --> B{"Is the change breaking?"}

    B -->|"No - safe change"| C["Add field with new field number\nAdd new RPC method\nAdd enum value at end\nMark field deprecated"]
    C --> D["Update order.proto in place\n(stays on v1)"]
    D --> E["Existing clients keep working\nNo migration needed"]

    B -->|"Yes - breaking change"| F["Renaming/renumbering a field\nChanging a field's type\nRemoving a field or RPC\nChanging request/response type"]
    F --> G["Create order_v2.proto\npackage order.v2"]
    G --> H["Implement v2 service\nalongside v1 (do not replace it)"]
    H --> I["Both v1 and v2 run in parallel"]
    I --> J["Clients migrate to v2\nat their own pace"]
    J --> K{"All known consumers\nmigrated?"}
    K -->|"No"| L["Keep v1 running\nTrack usage via logs/metrics"]
    L --> J
    K -->|"Yes"| M["Deprecate and remove v1"]