// Travel Planner Sample
// Demonstrates subagents with specialized travel expertise and colorful output

using AI.Port.Abstractions;
using AI.Port.Abstractions.Configuration;
using AI.Port.Github.SDK;

// Main program
Console.Clear();
ConsoleStyle.WriteHeader("AI.Port Travel Planner - Subagent Demo");

Console.WriteLine("  This demo shows how specialized subagents collaborate to plan trips.");
Console.WriteLine("  Each subagent has unique expertise and tools.");
ConsoleStyle.WriteLegend();
Console.WriteLine();

var factory = new GitHubCopilotAIPortFactory();

await using var port = await factory.CreateAsync(config => config
    .UseGitHubAuthentication()

    // Flight-related tools
    .AddTool(
        SearchFlights,
        "search_flights",
        "Searches for available flights between two cities on specified dates"
    )
    .AddTool(
        GetFlightDetails,
        "get_flight_details",
        "Gets detailed information about a specific flight"
    )
    .AddTool(
        CheckSeatAvailability,
        "check_seat_availability",
        "Checks available seats and classes on a flight"
    )

    // Hotel-related tools
    .AddTool(
        SearchHotels,
        "search_hotels",
        "Searches for hotels in a city with optional filters"
    )
    .AddTool(
        GetHotelDetails,
        "get_hotel_details",
        "Gets detailed information about a specific hotel"
    )
    .AddTool(
        CheckRoomAvailability,
        "check_room_availability",
        "Checks room availability and pricing for specific dates"
    )

    // Activity-related tools
    .AddTool(
        SearchActivities,
        "search_activities",
        "Searches for activities and attractions in a destination"
    )
    .AddTool(
        GetActivityDetails,
        "get_activity_details",
        "Gets detailed information about a specific activity"
    )
    .AddTool(
        CheckActivitySchedule,
        "check_activity_schedule",
        "Checks availability and scheduling for an activity"
    )

    // Budget tools
    .AddTool(
        CalculateTripBudget,
        "calculate_trip_budget",
        "Calculates estimated total cost for a trip"
    )
    .AddTool(
        ComparePrices,
        "compare_prices",
        "Compares prices across different options"
    )
    .AddTool(
        FindDeals,
        "find_deals",
        "Finds current deals and discounts for travel"
    )

    // Configure the main travel planner agent
    .AddAgent("travel_planner", agent => agent
        .WithModel("claude-opus-4.6")
        .WithStreaming()
        .WithSystemMessage("""
            You are a comprehensive travel planning assistant with access to specialized experts.
            
            Your team of experts:
            - flight_expert: Handles all flight searches, bookings, and airline questions
            - hotel_expert: Specializes in accommodations, from budget to luxury
            - activity_planner: Plans activities, tours, and local experiences
            - budget_advisor: Helps optimize costs and find the best deals
            
            When planning trips:
            1. Understand the traveler's preferences and constraints
            2. Delegate to appropriate experts for their specialties
            3. Coordinate between experts to create cohesive plans
            4. Always consider budget when making recommendations
            
            Be enthusiastic and helpful! Make travel planning enjoyable.
            """)

        // Flight Expert Subagent
        .WithCustomAgent(
            name: "flight_expert",
            prompt: """
                You are an expert flight consultant with deep knowledge of:
                - Airlines, routes, and connections
                - Flight classes and amenities
                - Best times to fly and avoid delays
                - Frequent flyer programs and upgrades
                - Airport tips and layover strategies
                
                When helping with flights:
                1. Search for options matching the traveler's needs
                2. Consider factors like duration, stops, and timing
                3. Explain trade-offs between price and convenience
                4. Suggest alternatives if the ideal option isn't available
                
                Always provide specific flight details and pricing.
                """,
            configure: builder => builder
                .WithDisplayName("Flight Expert")
                .WithDescription("Specialist in flights, airlines, and air travel")
                .WithTools("search_flights", "get_flight_details", "check_seat_availability")
        )

        // Hotel Expert Subagent
        .WithCustomAgent(
            name: "hotel_expert",
            prompt: """
                You are an expert hotel consultant with extensive knowledge of:
                - Hotel chains and independent properties
                - Room types and amenities
                - Location advantages and neighborhood guides
                - Loyalty programs and perks
                - Best value for different budgets
                
                When helping with accommodations:
                1. Understand preferences (location, amenities, budget)
                2. Search for matching properties
                3. Highlight unique features and potential drawbacks
                4. Consider proximity to planned activities
                
                Always mention check-in/out times and cancellation policies.
                """,
            configure: builder => builder
                .WithDisplayName("Hotel Expert")
                .WithDescription("Specialist in hotels, resorts, and accommodations")
                .WithTools("search_hotels", "get_hotel_details", "check_room_availability")
        )

        // Activity Planner Subagent
        .WithCustomAgent(
            name: "activity_planner",
            prompt: """
                You are an expert activity and experience planner with knowledge of:
                - Popular attractions and hidden gems
                - Tours, excursions, and local experiences
                - Cultural events and seasonal activities
                - Adventure sports and outdoor activities
                - Family-friendly vs adult-oriented options
                
                When planning activities:
                1. Consider the traveler's interests and energy levels
                2. Balance popular sites with unique experiences
                3. Account for travel time between activities
                4. Suggest optimal timing (morning vs evening)
                
                Create memorable experiences, not just checklists!
                """,
            configure: builder => builder
                .WithDisplayName("Activity Planner")
                .WithDescription("Specialist in activities, tours, and local experiences")
                .WithTools("search_activities", "get_activity_details", "check_activity_schedule")
        )

        // Budget Advisor Subagent
        .WithCustomAgent(
            name: "budget_advisor",
            prompt: """
                You are an expert travel budget advisor skilled in:
                - Cost estimation and trip budgeting
                - Finding deals, discounts, and promotions
                - Price comparison across providers
                - Money-saving tips without sacrificing quality
                - Currency considerations and payment strategies
                
                When advising on budget:
                1. Calculate realistic total costs
                2. Identify areas to save money
                3. Find current deals and promotions
                4. Suggest budget allocation strategies
                
                Help travelers get maximum value for their money!
                """,
            configure: builder => builder
                .WithDisplayName("Budget Advisor")
                .WithDescription("Specialist in travel budgets, deals, and cost optimization")
                .WithTools("calculate_trip_budget", "compare_prices", "find_deals")
                .WithInfer(true)
        )
    )
);

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("  Travel Planner initialized successfully!");
Console.ResetColor();
Console.WriteLine();

var session = await port.GetSessionAsync("travel_planner");

// Track current subagent for coloring content
string? currentSubagent = null;

async Task ProcessResponseAsync(string prompt)
{
    ConsoleStyle.WriteSubHeader($"Query: {prompt}");
    Console.WriteLine();

    await foreach (var chunk in session.SendStreamingAsync(prompt))
    {
        switch (chunk.Type)
        {
            case AgentResponseChunkType.SubagentSelected:
                currentSubagent = chunk.AgentName;
                ConsoleStyle.WriteAgentEvent("selected", chunk.AgentName ?? "unknown", "delegating task");
                break;

            case AgentResponseChunkType.SubagentStarted:
                currentSubagent = chunk.AgentName;
                ConsoleStyle.WriteAgentEvent("started", chunk.AgentName ?? "unknown", chunk.AgentDescription);
                Console.WriteLine();
                break;

            case AgentResponseChunkType.SubagentCompleted:
                ConsoleStyle.WriteAgentEvent("completed", chunk.AgentName ?? "unknown", "task finished");
                currentSubagent = null;
                Console.WriteLine();
                break;

            case AgentResponseChunkType.SubagentFailed:
                ConsoleStyle.WriteAgentEvent("failed", chunk.AgentName ?? "unknown", chunk.Error);
                currentSubagent = null;
                break;

            case AgentResponseChunkType.SubagentDeselected:
                if (currentSubagent != null)
                {
                    ConsoleStyle.WriteAgentEvent("deselected", currentSubagent);
                }
                currentSubagent = null;
                break;

            case AgentResponseChunkType.ToolStart:
                ConsoleStyle.WriteToolEvent(chunk.Content ?? "unknown", isStart: true, currentSubagent);
                break;

            case AgentResponseChunkType.ToolComplete:
                ConsoleStyle.WriteToolEvent(chunk.Content ?? "unknown", isStart: false, currentSubagent);
                break;

            case AgentResponseChunkType.Content:
                ConsoleStyle.WriteContent(chunk.Content, currentSubagent);
                break;

            case AgentResponseChunkType.Error:
                ConsoleStyle.WriteError(chunk.Error ?? "Unknown error");
                break;

            case AgentResponseChunkType.Idle:
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("  --- Response complete ---");
                Console.ResetColor();
                break;
        }
    }
    Console.WriteLine();
}

// Demo scenarios
ConsoleStyle.WriteHeader("Demo: Planning a Trip to Tokyo");

await ProcessResponseAsync("""
    I'm planning a 5-day trip to Tokyo in April. I'm interested in:
    - Cherry blossom viewing
    - Traditional temples and modern districts
    - Great local food experiences
    - Budget around $2000 for flights and hotel
    
    Can you help me find flights from San Francisco and a good hotel?
    """);

Console.WriteLine();
ConsoleStyle.WriteHeader("Demo: Finding Activities");

await ProcessResponseAsync("""
    What activities would you recommend for my Tokyo trip? 
    I love photography and would like to experience both traditional and modern Japan.
    """);

Console.WriteLine();
ConsoleStyle.WriteHeader("Demo: Budget Optimization");

await ProcessResponseAsync("""
    Can you help me optimize my budget? I want to make sure I'm getting good deals 
    and not overspending. What's the total estimated cost for this trip?
    """);

// Interactive mode
Console.WriteLine();
ConsoleStyle.WriteHeader("Interactive Mode");
Console.WriteLine("  Ask the travel planner anything! Type 'exit' to quit.");
Console.WriteLine();
Console.WriteLine("  Example queries:");
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine("    - Find me flights to Paris next month");
Console.WriteLine("    - What hotels are near Times Square?");
Console.WriteLine("    - Plan a romantic weekend in Venice");
Console.WriteLine("    - What's the best time to visit Bali?");
Console.ResetColor();
Console.WriteLine();

while (true)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.Write("  You: ");
    Console.ResetColor();
    
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    await ProcessResponseAsync(input);
}

await session.DisposeAsync();

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("  Thanks for using Travel Planner! Safe travels!");
Console.ResetColor();
Console.WriteLine();

// =============================================================================
// Tool Implementations (Simulated)
// =============================================================================

static string SearchFlights(string origin, string destination, string departureDate, string? returnDate = null)
{
    var flights = new[]
    {
        new { Airline = "United Airlines", Flight = "UA837", Depart = "10:30 AM", Arrive = "2:45 PM +1", Duration = "11h 15m", Stops = 0, Price = "$892" },
        new { Airline = "Japan Airlines", Flight = "JL001", Depart = "1:15 PM", Arrive = "4:30 PM +1", Duration = "11h 15m", Stops = 0, Price = "$1,245" },
        new { Airline = "ANA", Flight = "NH107", Depart = "6:00 PM", Arrive = "9:30 PM +1", Duration = "11h 30m", Stops = 0, Price = "$1,156" },
        new { Airline = "Delta", Flight = "DL275", Depart = "11:45 AM", Arrive = "6:20 PM +1", Duration = "14h 35m", Stops = 1, Price = "$756" }
    };

    var result = $"""
        Flight Search Results: {origin} -> {destination}
        Departure: {departureDate}{(returnDate != null ? $" | Return: {returnDate}" : " (One-way)")}
        
        Found {flights.Length} flights:
        
        """;

    foreach (var f in flights)
    {
        result += $"""
            {f.Airline} {f.Flight}
              Depart: {f.Depart} | Arrive: {f.Arrive}
              Duration: {f.Duration} | Stops: {(f.Stops == 0 ? "Nonstop" : $"{f.Stops} stop")}
              Price: {f.Price}
            
            """;
    }

    return result;
}

static string GetFlightDetails(string flightNumber)
{
    return $"""
        Flight Details: {flightNumber}
        
        Aircraft: Boeing 787-9 Dreamliner
        Seat Configuration: 3-3-3 (Economy), 2-2-2 (Business)
        
        Amenities:
        - Personal entertainment screen
        - USB and AC power outlets
        - Wi-Fi available ($)
        - Complimentary meals and beverages
        
        Baggage:
        - Carry-on: 1 bag + 1 personal item
        - Checked: 2 bags included (50 lbs each)
        
        On-time Performance: 87%
        """;
}

static string CheckSeatAvailability(string flightNumber, string seatClass = "economy")
{
    return $"""
        Seat Availability for {flightNumber} ({seatClass}):
        
        Economy Class: 45 seats available
        - Window seats: 12 available
        - Aisle seats: 18 available
        - Extra legroom: 6 available (+$89)
        
        Business Class: 8 seats available
        - Lie-flat seats: 4 available
        - Standard business: 4 available
        
        First Class: 2 seats available
        """;
}

static string SearchHotels(string city, string checkIn, string checkOut, string? priceRange = null)
{
    var hotels = new[]
    {
        new { Name = "Park Hyatt Tokyo", Stars = 5, Location = "Shinjuku", Price = "$450/night", Rating = "9.2" },
        new { Name = "The Peninsula Tokyo", Stars = 5, Location = "Marunouchi", Price = "$520/night", Rating = "9.4" },
        new { Name = "Shinjuku Granbell Hotel", Stars = 4, Location = "Shinjuku", Price = "$145/night", Rating = "8.6" },
        new { Name = "HOTEL GROOVE SHINJUKU", Stars = 4, Location = "Shinjuku", Price = "$175/night", Rating = "8.8" },
        new { Name = "Tokyu Stay Shinjuku", Stars = 3, Location = "Shinjuku", Price = "$95/night", Rating = "8.2" }
    };

    var result = $"""
        Hotel Search Results: {city}
        Check-in: {checkIn} | Check-out: {checkOut}
        {(priceRange != null ? $"Price Range: {priceRange}" : "")}
        
        Found {hotels.Length} hotels:
        
        """;

    foreach (var h in hotels)
    {
        result += $"""
            {new string('*', h.Stars)} {h.Name}
              Location: {h.Location}
              Price: {h.Price} | Guest Rating: {h.Rating}/10
            
            """;
    }

    return result;
}

static string GetHotelDetails(string hotelName)
{
    return $"""
        Hotel Details: {hotelName}
        
        Location: Central Shinjuku, 5 min walk to station
        
        Room Types:
        - Standard Double: 25 sqm, city view
        - Deluxe King: 35 sqm, park view
        - Suite: 55 sqm, panoramic view
        
        Amenities:
        - Free high-speed WiFi
        - Fitness center (24hr)
        - On-site restaurants (Japanese, French)
        - Spa and wellness center
        - Concierge service
        - Airport shuttle (fee)
        
        Check-in: 3:00 PM | Check-out: 11:00 AM
        Cancellation: Free until 48 hours before
        """;
}

static string CheckRoomAvailability(string hotelName, string roomType, string checkIn, string checkOut)
{
    return $"""
        Room Availability: {hotelName}
        Room Type: {roomType}
        Dates: {checkIn} to {checkOut}
        
        Availability: 3 rooms available
        
        Pricing:
        - Room rate: $175/night
        - Taxes & fees: $25/night
        - Total (5 nights): $1,000
        
        Special Offers:
        - Book 3+ nights: 10% off
        - Prepaid rate: Additional 5% off
        
        Best Available Rate: $855 (total)
        """;
}

static string SearchActivities(string destination, string? category = null)
{
    var activities = new[]
    {
        new { Name = "Senso-ji Temple & Asakusa Walking Tour", Category = "Cultural", Duration = "3 hours", Price = "$45", Rating = "4.8" },
        new { Name = "Tokyo Skytree & Sumida River Cruise", Category = "Sightseeing", Duration = "4 hours", Price = "$65", Rating = "4.6" },
        new { Name = "Tsukiji Outer Market Food Tour", Category = "Food", Duration = "3.5 hours", Price = "$85", Rating = "4.9" },
        new { Name = "Shibuya & Harajuku Photography Walk", Category = "Photography", Duration = "2.5 hours", Price = "$55", Rating = "4.7" },
        new { Name = "Traditional Tea Ceremony Experience", Category = "Cultural", Duration = "1.5 hours", Price = "$40", Rating = "4.9" },
        new { Name = "Day Trip to Mt. Fuji & Hakone", Category = "Day Trip", Duration = "10 hours", Price = "$125", Rating = "4.7" }
    };

    var result = $"""
        Activities in {destination}
        {(category != null ? $"Category: {category}" : "All Categories")}
        
        Found {activities.Length} activities:
        
        """;

    foreach (var a in activities)
    {
        result += $"""
            [{a.Category}] {a.Name}
              Duration: {a.Duration} | Price: {a.Price}
              Rating: {a.Rating}/5.0
            
            """;
    }

    return result;
}

static string GetActivityDetails(string activityName)
{
    return $"""
        Activity Details: {activityName}
        
        Description:
        Immerse yourself in Tokyo's rich cultural heritage with this 
        expertly guided experience. Perfect for photography enthusiasts 
        and culture lovers alike.
        
        Highlights:
        - Expert English-speaking guide
        - Small group (max 12 people)
        - Skip-the-line access
        - Traditional costume photo opportunity
        - Local snack tastings included
        
        Meeting Point: JR Asakusa Station, Exit 1
        Available: Daily at 9:00 AM and 2:00 PM
        
        What's Included:
        - Professional guide
        - All entrance fees
        - Light refreshments
        
        Cancellation: Full refund if cancelled 24h before
        """;
}

static string CheckActivitySchedule(string activityName, string date)
{
    return $"""
        Schedule for: {activityName}
        Date: {date}
        
        Available Time Slots:
        - 9:00 AM - 8 spots remaining
        - 2:00 PM - 3 spots remaining (Popular!)
        
        Pricing:
        - Adult: $55
        - Child (6-12): $35
        - Private tour option: $200 (up to 4 people)
        
        Weather Forecast: Partly cloudy, 68F
        Cherry Blossom Status: Peak bloom expected!
        """;
}

static string CalculateTripBudget(string destination, int nights, int travelers = 1)
{
    return $"""
        Trip Budget Estimate: {destination}
        Duration: {nights} nights | Travelers: {travelers}
        
        Flights (round-trip):
          Economy class: $892 x {travelers} = ${892 * travelers}
          
        Accommodation:
          Mid-range hotel: $150/night x {nights} nights = ${150 * nights}
          
        Activities & Tours:
          Estimated: $50/day x {nights} days = ${50 * nights}
          
        Food & Dining:
          Estimated: $75/day x {nights} days = ${75 * nights}
          
        Transportation (local):
          7-day JR Pass: $200 x {travelers} = ${200 * travelers}
          
        Miscellaneous:
          Shopping, souvenirs, tips: $200
        
        ========================================
        TOTAL ESTIMATED: ${(892 * travelers) + (150 * nights) + (50 * nights) + (75 * nights) + (200 * travelers) + 200}
        
        Budget Tips:
        - Book flights 2-3 months in advance for best prices
        - Consider capsule hotels to save on accommodation
        - Get a Suica card for convenient local transport
        """;
}

static string ComparePrices(string category, string item1, string item2)
{
    return $"""
        Price Comparison: {category}
        
        Option A: {item1}
        - Base price: $892
        - Total with fees: $945
        - Flexibility: Standard (change fee $150)
        
        Option B: {item2}
        - Base price: $756
        - Total with fees: $825
        - Flexibility: Basic (non-refundable)
        
        Savings with Option B: $120
        Trade-off: 3.5 hour longer flight time
        
        Recommendation: Option A for comfort, Option B for budget
        """;
}

static string FindDeals(string destination, string? category = null)
{
    return $"""
        Current Deals for {destination}
        {(category != null ? $"Category: {category}" : "")}
        
        HOT DEALS:
        
        [FLIGHTS] Spring Sale - United Airlines
          San Francisco -> Tokyo: $749 round-trip
          Valid for travel: April 1-30
          Book by: March 15
          Savings: $143 off regular price
        
        [HOTELS] Cherry Blossom Package
          Shinjuku Granbell Hotel
          5 nights + breakfast: $650 (was $725)
          Includes: Welcome drink, late checkout
        
        [ACTIVITIES] Combo Saver
          Buy 3 tours, get 15% off
          Popular combo: Temple + Food + Skytree
          Total savings: ~$25
        
        [BUNDLE] Flight + Hotel Package
          United + Park Hyatt (5 nights)
          Package price: $2,850 (save $340)
        
        Pro Tip: Prices typically drop on Tuesdays!
        """;
}

// =============================================================================
// Console Styling Helper Class
// =============================================================================

static class ConsoleStyle
{
    // Subagent colors - each agent gets a distinct color
    public static readonly Dictionary<string, ConsoleColor> AgentColors = new()
    {
        ["flight_expert"] = ConsoleColor.Cyan,
        ["hotel_expert"] = ConsoleColor.Magenta,
        ["activity_planner"] = ConsoleColor.Yellow,
        ["budget_advisor"] = ConsoleColor.Green
    };

    public static void WriteHeader(string text)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.BackgroundColor = ConsoleColor.DarkBlue;
        Console.WriteLine($" {text.PadRight(68)} ");
        Console.ResetColor();
        Console.WriteLine();
    }

    public static void WriteSubHeader(string text)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(new string('-', 70));
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  {text}");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(new string('-', 70));
        Console.ResetColor();
    }

    public static void WriteAgentEvent(string eventType, string agentName, string? details = null)
    {
        var color = AgentColors.GetValueOrDefault(agentName, ConsoleColor.Gray);
        var icon = eventType switch
        {
            "selected" => "-->",
            "started" => "[+]",
            "completed" => "[x]",
            "failed" => "[!]",
            "deselected" => "<--",
            _ => "[ ]"
        };

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"  {DateTime.Now:HH:mm:ss} ");
        Console.ForegroundColor = color;
        Console.Write($"{icon} ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"{agentName.ToUpper()}");
        
        if (details != null)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($" - {details}");
        }
        Console.WriteLine();
        Console.ResetColor();
    }

    public static void WriteToolEvent(string toolName, bool isStart, string? agentName = null)
    {
        var color = agentName != null 
            ? AgentColors.GetValueOrDefault(agentName, ConsoleColor.Gray) 
            : ConsoleColor.DarkYellow;
        
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"  {DateTime.Now:HH:mm:ss} ");
        Console.ForegroundColor = color;
        Console.Write(isStart ? "    > " : "    < ");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"{toolName}");
        Console.ResetColor();
    }

    public static void WriteContent(string? content, string? currentAgent = null)
    {
        if (string.IsNullOrEmpty(content)) return;
        
        var color = currentAgent != null 
            ? AgentColors.GetValueOrDefault(currentAgent, ConsoleColor.White) 
            : ConsoleColor.White;
        
        Console.ForegroundColor = color;
        Console.Write(content);
        Console.ResetColor();
    }

    public static void WriteError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  [ERROR] {message}");
        Console.ResetColor();
    }

    public static void WriteLegend()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  Subagent Legend:");
        foreach (var (agent, color) in AgentColors)
        {
            Console.ForegroundColor = color;
            Console.Write($"    [{agent}]");
        }
        Console.WriteLine();
        Console.ResetColor();
    }
}
