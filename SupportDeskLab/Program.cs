using System;
using System.Collections.Generic;
using System.Linq;
// Note: We reference the Utility's nested classes using the static directive
using static SupportDeskLab.Utility;

namespace SupportDeskLab
{
    class Program
    {
        // NextTicketId must be static and an int, as used by the Ticket constructor
        static int NextTicketId = 1;

        // Create Customer Dictionary (Key: string CustomerId, Value: Customer object)
        static Dictionary<string, Customer> Customers = new Dictionary<string, Customer>();

        // Create Ticket Queue (FIFO)
        static Queue<Ticket> Tickets = new Queue<Ticket>();

        // Create UndoEvent stack (LIFO). We use the base class from Utility.cs
        static Stack<Utility.UndoEvent> UndoStack = new Stack<Utility.UndoEvent>();

        static void Main()
        {
            initCustomer();

            while (true)
            {
                Console.WriteLine("\n=== Support Desk ===");
                Console.WriteLine("[1] Add customer");
                Console.WriteLine("[2] Find customer");
                Console.WriteLine("[3] Create ticket");
                Console.WriteLine("[4] Serve next ticket");
                Console.WriteLine("[5] List customers");
                Console.WriteLine("[6] List tickets");
                Console.WriteLine("[7] Undo last action");
                Console.WriteLine("[0] Exit");
                Console.Write("Choose: ");
                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1": AddCustomer(); break;
                    case "2": FindCustomer(); break;
                    case "3": CreateTicket(); break;
                    case "4": ServeNext(); break;
                    case "5": ListCustomers(); break;
                    case "6": ListTickets(); break;
                    case "7": Undo(); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid option."); break;
                }
            }
        }

        // DO NOT MODIFY THIS METHOD (seed customers)
        static void initCustomer()
        {
            Customers["C001"] = new Customer("C001", "Ava Martin", "ava@example.com");
            Customers["C002"] = new Customer("C002", "Ben Parker", "ben@example.com");
            Customers["C003"] = new Customer("C003", "Chloe Diaz", "chloe@example.com");
        }

        static void AddCustomer()
        {
            Console.Write("New CustomerId (e.g., C004): ");
            string id = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(id) || Customers.ContainsKey(id))
            {
                Console.WriteLine(string.IsNullOrEmpty(id) ? "Invalid ID." : "Customer already exists.");
                return;
            }

            Console.Write("Name: ");
            string name = Console.ReadLine()?.Trim();

            Console.Write("Email: ");
            string email = Console.ReadLine()?.Trim();

            Customer newCustomer = new Customer(id, name, email);
            Customers.Add(id, newCustomer);

            // Push UndoAddCustomer event
            UndoStack.Push(new Utility.UndoAddCustomer(newCustomer));

            Console.WriteLine($"Added: {newCustomer.ToString()}");
        }

        static void FindCustomer()
        {
            Console.Write("Enter CustomerId: ");
            string id = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(id))
            {
                Console.WriteLine("Invalid ID.");
                return;
            }

            // Dictionary.TryGetValue for lookup
            if (Customers.TryGetValue(id, out var customer))
            {
                Console.WriteLine($"Found: {customer.ToString()}");
            }
            else
            {
                Console.WriteLine("Not found.");
            }
        }

        static void CreateTicket()
        {
            Console.Write("CustomerId: ");
            string id = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(id) || !Customers.ContainsKey(id))
            {
                Console.WriteLine("Customer not found. Please check the ID.");
                return;
            }

            Console.Write("Subject: ");
            string subject = Console.ReadLine() ?? string.Empty;

            // Ticket constructor uses int for ID
            var ticket = new Ticket(NextTicketId, id, subject);
            NextTicketId++;

            // Enqueue ticket to Queue
            Tickets.Enqueue(ticket);

            // Push UndoCreateTicket event
            UndoStack.Push(new Utility.UndoCreateTicket(ticket));

            // Use the Ticket.ToString() method for output
            Console.WriteLine($"Created ticket: {ticket.ToString()}");
        }

        static void ServeNext()
        {
            if (Tickets.Count == 0)
            {
                Console.WriteLine("No tickets to serve.");
                return;
            }

            // Dequeue ticket from Queue
            var servedTicket = Tickets.Dequeue();

            // Push UndoServeTicket event
            UndoStack.Push(new Utility.UndoServeTicket(servedTicket));

            // Use the Ticket.ToString() method for output
            Console.WriteLine($"Served ticket: {servedTicket.ToString()}");
        }

        static void ListCustomers()
        {
            Console.WriteLine("-- Customers --");
            if (Customers.Count == 0)
            {
                Console.WriteLine("(none)");
                return;
            }

            // Iterate through Dictionary values
            foreach (var customer in Customers.Values)
            {
                Console.WriteLine(customer.ToString());
            }
        }

        static void ListTickets()
        {
            Console.WriteLine("-- Tickets (front to back) --");
            if (Tickets.Count == 0)
            {
                Console.WriteLine("(none)");
                return;
            }

            // Iterate through Queue
            foreach (var ticket in Tickets)
            {
                Console.WriteLine(ticket.ToString());
            }
        }

        static void Undo()
        {
            if (UndoStack.Count == 0)
            {
                Console.WriteLine("Nothing to undo.");
                return;
            }

            // Pop the last event from the Stack
            var lastEvent = UndoStack.Pop();

            // Use type checking (is) to determine the action
            if (lastEvent is Utility.UndoAddCustomer addCustomerEvent)
            {
                // Action: Reverse AddCustomer -> Remove Customer from Dictionary
                if (Customers.Remove(addCustomerEvent.Customer.CustomerId))
                {
                    Console.WriteLine($"Undo: Removed customer {addCustomerEvent.Customer.CustomerId}");
                }
                else
                {
                    Console.WriteLine("Undo failed: Customer not found.");
                }
            }
            else if (lastEvent is Utility.UndoCreateTicket createTicketEvent)
            {
                // Action: Reverse CreateTicket -> Remove Ticket from Queue
                var ticketToRemove = createTicketEvent.Ticket;
                var tempQueue = new Queue<Ticket>();
                bool removed = false;

                // Rebuild the queue, skipping the ticket we need to remove
                while (Tickets.Count > 0)
                {
                    var currentTicket = Tickets.Dequeue();
                    if (!removed && currentTicket.TicketId == ticketToRemove.TicketId)
                    {
                        removed = true;
                        continue; // Skip, effectively removing it
                    }
                    tempQueue.Enqueue(currentTicket);
                }
                Tickets = tempQueue;

                if (removed)
                {
                    Console.WriteLine($"Undo: Deleted ticket #{ticketToRemove.TicketId}");
                }
                else
                {
                    Console.WriteLine($"Undo: Ticket #{ticketToRemove.TicketId} not found in queue.");
                }
            }
            else if (lastEvent is Utility.UndoServeTicket serveTicketEvent)
            {
                // Action: Reverse ServeTicket -> Restore Ticket to the front of the Queue
                var ticketToRestore = serveTicketEvent.Ticket;

                // Use LINQ Concat to place the ticket at the front
                var newSequence = new[] { ticketToRestore }.Concat(Tickets);
                Tickets = new Queue<Ticket>(newSequence);

                Console.WriteLine($"Undo: Restored served ticket #{ticketToRestore.TicketId} to the front.");
            }
            else
            {
                Console.WriteLine("Unknown undo action.");
            }
        }
    }
}