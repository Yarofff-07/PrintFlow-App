# PrintFlow — Order Management System for a 3D Printing Workshop

## 1.1. Project Description

Develop a software product to automate the operations of a small 3D printing workshop that simultaneously works with multiple 3D printers, various materials, and customer orders.

The system must provide centralized order management, printing cost calculation, and equipment workload scheduling.

## 1.2. Target Audience

3D printing workshops, engineering laboratories, manufacturing companies, and educational institutions.

## 1.3. Functional Requirements

- Create and edit 3D printer profiles, including printer model, power consumption, and equipment status.
- Maintain a material catalog containing material type, color, price, and available stock.
- Create customer orders with the ability to attach STL files.
- Enter the estimated printing duration and required material weight.
- Automatically calculate the manufacturing cost of each printed item.
- Assign orders to specific printers and manage the print queue.
- Manage order statuses: New, Scheduled, In Progress, Completed, and Cancelled.
- Generate basic statistics on completed orders and consumed materials.

## 1.4. Business Logic Requirements

- The manufacturing cost of each item must account for material costs, estimated electricity consumption, and additional expenses.
- The system must warn users about insufficient material stock and equipment scheduling conflicts.
- Upon order completion, the remaining stock of the consumed material must be updated.

## 1.5. Recommended Technologies

Any modern Full Stack technology stack, a relational database, and file storage.

Additionally, Three.js may be used for 3D STL model preview.

## 1.6. MVP Acceptance Criteria

The system must contain at least three registered 3D printers, five materials, and ten test orders.

The complete order processing workflow must be implemented, from order creation to completion and material consumption.

## 1.7. Additional Features

- 3D model visualization.
- Equipment scheduling calendar.
- Export of commercial quotations to PDF.

**Outside the Scope of the MVP:**
- Direct control of 3D printers.
- Development of a custom slicer.
