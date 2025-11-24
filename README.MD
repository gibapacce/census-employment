# Employment API

A full-stack application for querying U.S. employment statistics by state and quarter using data from the U.S. Census Bureau's Quarterly Workforce Indicators (QWI) API.

## Overview

This application allows users to explore employment data across U.S. states with optional demographic breakdowns by sex (male/female). 

## Tech Stack

**Backend:**
- .NET 8 (C#)
- ASP.NET Core
- Memory Cache
- HttpClient with custom factories

**Frontend:**
- React with TypeScript
- Vite

**External API:**
- U.S. Census Bureau QWI API (no key required)

## Installation & Setup

### Prerequisites

- .NET 8 SDK or later
- Node.js 18+ and npm

### Backend Setup

1. **Clone the repository:**
   ```bash
   git clone https://github.com/gibapacce/census-employment.git
   cd Employment
   ```

2. **Restore dependencies:**
   ```bash
   dotnet restore
   ```

3. **Build the project:**
   ```bash
   dotnet build
   ```

4. **Run the backend:**
   ```bash
   dotnet run
   ```
   - Backend runs on `https://localhost:5000` (HTTPS) or `http://localhost:5001` (HTTP)
   - Swagger UI available at `https://localhost:5000/swagger`

### Frontend Setup

1. **Navigate to frontend directory:**
   ```bash
   cd Employment/employment-frontend
   ```

2. **Install dependencies:**
   ```bash
   npm install
   ```

3. **Run development server:**
   ```bash
   npm run dev
   ```
   - Frontend runs on `http://localhost:5173` by default

4. **Build for production:**
   ```bash
   npm run build
   ```

## Project Structure

```
backend/
├── Models/
│   ├── Services/
│   │   ├── StateService.cs              # FIPS state code management
│   │   ├── CensusApiService.cs          # Census Bureau API integration
│   │   └── QuartersDiscoveryService.cs  # Dynamic quarter discovery
│   ├── EmploymentData.cs                # Data model
│   └── EmploymentRequest.cs             # Request contract
├── Controllers/
│   └── EmploymentController.cs          # API endpoints
└── Program.cs                           # Dependency injection & middleware

frontend/
└─ src/
   ├── api/
   │   └── employmentApi.ts         # API client
   ├── types/
   │   └── employment.ts            # TypeScript interfaces
   ├── components/
   │   └── [React components]
   └── App.tsx
```

## API Endpoints

### GET `/api/employment/states`
Returns all available states with FIPS codes for the state dropdown.

**Response:**
```json
[
  {
    "code": "01",
    "name": "Alabama",
    "abbreviation": "AL",
    "isAggregate": false
  },
  {
    "code": "ALL",
    "name": "All States",
    "abbreviation": "ALL",
    "isAggregate": true
  }
]
```

### GET `/api/employment/quarters`
Returns available quarters discovered from the Census API (cached for 24 hours).

**Response:**
```json
["2023-Q4", "2023-Q3", "2023-Q2", "2023-Q1", ...]
```

### GET `/api/employment/default-quarter`
Returns the most recent available quarter for initializing the UI.

**Response:**
```json
"2023-Q4"
```

### POST `/api/employment/search`
Fetches employment data based on filters. Server-side fetches from Census API and computes results.

**Request:**
```json
{
  "stateCodes": ["01", "06"],
  "quarter": "2023-Q4",
  "includeSexBreakdown": true
}
```

**Response:**
```json
[
  {
    "stateCode": "01",
    "stateName": "Alabama",
    "quarter": "2023-Q4",
    "total": 1875000,
    "male": 950000,
    "female": 925000
  }
]
```

### POST `/api/employment/refresh-quarters`
Force refresh cached quarters (admin/manual update).

**Response:**
```json
{
  "message": "Quarters refreshed",
  "quarters": ["2023-Q4", "2023-Q3", ...]
}
```

## Architecture & Data Flow

### Overview Diagram

```
┌──────────────┐
│  React UI    │
└──────┬───────┘
       │ HTTP (JSON)
       ↓
┌──────────────────────────────┐
│  EmploymentController         │
│  - GET /states               │
│  - GET /quarters             │
│  - POST /search              │
│  - GET /default-quarter      │
└──────┬───────────────────────┘
       │
       ├─→ StateService
       │   (FIPS code lookup)
       │
       ├─→ QuartersDiscoveryService
       │   (Cache: 24h)
       │   └─→ Tests quarters against Census API
       │
       └─→ CensusApiService
           (Cache: 6h with 30min sliding)
           (Throttle: 6 concurrent requests)
           └─→ Census Bureau QWI API
               (https://api.census.gov/data/timeseries/qwi/sa)
```

### Data Flow for Employment Search

1. **Frontend** sends filter request (states, quarter, sex breakdown)
2. **Controller** validates and routes to `CensusApiService`
3. **StateService** normalizes state codes (handles "ALL" selection)
4. **CensusApiService**:
   - Checks memory cache for each state/quarter/sex combination
   - Fetches from Census API if not cached
   - Applies throttling (max 6 concurrent requests to Census API)
   - Parses JSON response and extracts employment numbers
5. **Controller** returns aggregated results sorted by state name
6. **Frontend** displays results

## Key Design Decisions & Trade-offs

### ✅ Server-Side Fetching
- **Why**: Avoids CORS issues, reduces client bandwidth
- **Trade-off**: Adds latency compared to direct client-side fetch, but more secure and maintainable

### ✅ Dynamic Quarter Discovery
- **Why**: Quarters are discovered from actual API data, always up-to-date
- **Trade-off**: Slower startup (tests multiple quarters), but cached for 24 hours

### ✅ Caching Strategy (6-hour TTL, 30-min sliding)
- **Why**: Balances freshness with performance; reduces Census API load
- **Trade-off**: Data can be up to 6 hours stale, Census rarely updates

### ✅ Request Throttling (6 concurrent max)
- **Why**: Prevents overwhelming Census API and hitting rate limits
- **Trade-off**: Slightly slower for bulk requests with many states, but more reliable

### ✅ In-Memory Cache
- **Why**: Simpler, no external dependencies, sufficient for typical usage
- **Trade-off**: Not shared across multiple backend instances, suitable for single-instance deployments

### ✅ Hardcoded FIPS State Codes
- **Why**: FIPS codes are stable; lookup is fast and deterministic
- **Trade-off**: Requires manual update if new territories are added

### ✅ No Authentication
- **Why**: Census API requires no key; public data
- **Trade-off**: No rate limiting per user;

## Troubleshooting

### Census API Timeouts
- Check internet connection
- Census API may be temporarily unavailable
- Monitor cache refresh endpoint

### No Quarters Available
- Verify Census API is accessible: `curl https://api.census.gov/data/timeseries/qwi.html`
- Try refreshing quarters via `/refresh-quarters` endpoint

### Port Conflicts
Backend default: 5000, Frontend default: 5173
- Modify `Program.cs` (backend) or `vite.config.ts` (frontend) if needed

## References

- [Census Bureau QWI API Documentation](https://api.census.gov/data/timeseries/qwi.html)
- [FIPS State Codes](https://transition.fcc.gov/oet/info/maps/census/fips/fips.txt)

## License

MIT