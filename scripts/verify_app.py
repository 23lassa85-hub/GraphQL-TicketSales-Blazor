import json
import os
import time
import urllib.request
import urllib.parse
import urllib.error

BASE = os.environ.get("BASE_URL", "http://localhost:5070")

def request(path, data=None, method=None, headers=None):
    h = headers or {}
    body = None
    if data is not None:
        body = json.dumps(data).encode("utf-8") if not isinstance(data, (bytes, str)) else (data.encode("utf-8") if isinstance(data, str) else data)
        h = {**h, "Content-Type": "application/json"}
    req = urllib.request.Request(BASE + path, data=body, headers=h, method=method)
    with urllib.request.urlopen(req, timeout=15) as resp:
        return resp.status, resp.read().decode("utf-8")

def gql(query, variables=None, path="/graphql"):
    status, raw = request(path, {"query": query, "variables": variables or {}})
    assert status == 200, raw[:500]
    payload = json.loads(raw)
    return payload

# wait for startup
for _ in range(40):
    try:
        request("/")
        break
    except Exception:
        time.sleep(0.5)
else:
    raise SystemExit("App did not start on port 5070")

query = """
query {
  allTrains { id number name routeFrom routeTo departureTime arrivalTime totalSeats soldSeats freeSeats }
  trainPassengers(trainId: 1) {
    personalData { id fullName dateOfBirth passport gender phone email address }
    ticketsCount
    tickets { ticketId carriageNumber seatNumber price soldAt sellerFullName }
  }
  freeSeats(trainId: 1) { ticketId trainId trainNumber carriageNumber carriageType seatNumber price }
  passengerMovementReport(passengerId: 1) {
    passenger { id fullName passport address }
    totalMovements totalSpent
    movements { ticketId trainNumber routeFrom routeTo departureTime carriageNumber seatNumber price soldAt sellerFullName }
  }
  soldTicketsCostByPeriod(from: "2020-01-01T00:00:00Z", to: "2030-01-01T00:00:00Z") {
    from to soldTicketsCount totalCost bySellers { sellerId sellerFullName ticketsSold totalCost }
    tickets { ticketId price soldAt passengerFullName sellerFullName }
  }
  soldTicketsCostByTrain(trainId: 1) {
    trainId trainNumber ticketStatus ticketsCount totalCost
    tickets { ticketId carriageNumber seatNumber price passengerFullName }
  }
  unsoldTicketsCostByTrain(trainId: 1) {
    trainId trainNumber ticketStatus ticketsCount totalCost
    tickets { ticketId carriageNumber seatNumber price }
  }
  passengerBySeat(trainId: 1, carriageNumber: 1, seatNumber: 1) {
    trainNumber carriageNumber seatNumber price soldAt sellerFullName
    passenger { id fullName passport gender phone email address }
  }
  carriagePassengers(trainId: 1, carriageNumber: 1) {
    trainNumber carriageNumber carriageType totalSeats soldSeats
    passengers { seatNumber price sellerFullName passenger { id fullName passport phone email address } }
  }
  freeSeatsByPriceRange(trainId: 1, minPrice: 5000, maxPrice: 6500) {
    ticketId carriageNumber seatNumber price
  }
  allPassengers { id fullName }
  allSellers { id fullName }
}
"""

res = gql(query)
assert "errors" not in res, res.get("errors")
d = res["data"]

# 1
trains = {t["id"]: t for t in d["allTrains"]}
assert len(trains) == 4
assert all(t["totalSeats"] == t["soldSeats"] + t["freeSeats"] for t in trains.values())

# 2
assert len(d["trainPassengers"]) == trains[1]["soldSeats"] or sum(x["ticketsCount"] for x in d["trainPassengers"]) == trains[1]["soldSeats"]
assert sum(x["ticketsCount"] for x in d["trainPassengers"]) == trains[1]["soldSeats"]
assert all(len(x["personalData"]) == 8 for x in d["trainPassengers"])

# 3
assert len(d["freeSeats"]) == trains[1]["freeSeats"]
free_ids_before = {s["ticketId"] for s in d["freeSeats"]}

# 4
mov = d["passengerMovementReport"]
assert mov["totalMovements"] == len(mov["movements"])
assert abs(mov["totalSpent"] - sum(m["price"] for m in mov["movements"])) < 0.01
print(f"Passenger 1 movements: {mov['totalMovements']}, spent: {mov['totalSpent']}")

# 5 vs 6 (all trains)
period = d["soldTicketsCostByPeriod"]
assert abs(period["totalCost"] - sum(t["price"] for t in period["tickets"])) < 0.01

# 6
sold_rep = d["soldTicketsCostByTrain"]
assert sold_rep["ticketsCount"] == trains[1]["soldSeats"]
assert abs(sold_rep["totalCost"] - sum(t["price"] for t in sold_rep["tickets"])) < 0.01

# 7
unsold_rep = d["unsoldTicketsCostByTrain"]
assert unsold_rep["ticketsCount"] == trains[1]["freeSeats"]
assert abs(unsold_rep["totalCost"] - sum(t["price"] for t in unsold_rep["tickets"])) < 0.01

# cross period vs sum of sold per train
all_sold_sum = 0.0
all_sold_count = 0
for tid in trains:
    sr = gql(f'{{ soldTicketsCostByTrain(trainId: {tid}) {{ ticketsCount totalCost }} }}')["data"]["soldTicketsCostByTrain"]
    all_sold_sum += sr["totalCost"]
    all_sold_count += sr["ticketsCount"]
assert abs(period["totalCost"] - all_sold_sum) < 0.01
assert period["soldTicketsCount"] == all_sold_count

# 8 & 9
sp = d["passengerBySeat"]
cp = d["carriagePassengers"]
assert sp["carriageNumber"] == 1 and sp["seatNumber"] == 1
matching = [p for p in cp["passengers"] if p["passenger"]["id"] == sp["passenger"]["id"]]
assert len(matching) == 1
assert cp["soldSeats"] == len(cp["passengers"])

# 10
prices = d["freeSeatsByPriceRange"]
expected_pr = [s for s in d["freeSeats"] if 5000 <= s["price"] <= 6500]
assert len(prices) == len(expected_pr) and all(5000 <= s["price"] <= 6500 for s in prices)
print("All 10 GraphQL queries verified OK.")

# Negative cases
for q in [
    '{ passengerBySeat(trainId: 1, carriageNumber: 1, seatNumber: 2) { trainNumber } }',
    '{ freeSeats(trainId: 999) { ticketId } }',
    '{ freeSeatsByPriceRange(trainId: 1, minPrice: 9000, maxPrice: 1000) { ticketId } }',
]:
    r = gql(q)
    assert "errors" in r, f"Expected error for {q}"
print("GraphQL validation errors OK:", [q[:35] for q in ["free seats", "bad train", "bad range"]])

# Mutations sell + refund
sell = gql('mutation { sellTicket(trainId: 1, carriageNumber: 1, seatNumber: 2, passengerId: 2, sellerId: 1) { ticketId message passengerFullName price } }')
assert "errors" not in sell, sell
bought = sell["data"]["sellTicket"]
tid = bought["ticketId"]
free_after = gql('{ freeSeats(trainId: 1) { ticketId } }')["data"]["freeSeats"]
assert len(free_after) == len(d["freeSeats"]) - 1
by_seat = gql('{ passengerBySeat(trainId: 1, carriageNumber: 1, seatNumber: 2) { passenger { id fullName } } }')["data"]["passengerBySeat"]
assert by_seat["passenger"]["id"] == 2
refund = gql(f'mutation {{ refundTicket(ticketId: {tid}) {{ ticketId message }} }}')
assert "errors" not in refund, refund
free_restored = gql('{ freeSeats(trainId: 1) { ticketId } }')["data"]["freeSeats"]
assert {s["ticketId"] for s in free_restored} == free_ids_before
print("GraphQL sell/refund mutations verified OK.")

# Alias /graphgl like teacher example
alias_res = gql('{ allTrains { number } }', path="/graphgl")
assert len(alias_res["data"]["allTrains"]) == 4

# MVC pages (forces Razor compilation)
mvc_urls = [
    "/", "/Tickets/Trains", "/Tickets/TrainPassengers?trainId=1", "/Tickets/FreeSeats?trainId=1",
    "/Tickets/PassengerReport?passengerId=1",
    "/Tickets/PeriodSales?from=2020-01-01T00:00&to=2030-01-01T00:00",
    "/Tickets/TrainSoldSales?trainId=1", "/Tickets/TrainUnsoldSales?trainId=1",
    "/Tickets/SeatPassenger?trainId=1&carriageNumber=1&seatNumber=1",
    "/Tickets/CarriagePassengers?trainId=1&carriageNumber=1",
    "/Tickets/PriceRangeSeats?trainId=1&minPrice=5000&maxPrice=6500",
    "/Tickets/SeatPassenger?trainId=1&carriageNumber=1&seatNumber=2",
]
for url in mvc_urls:
    st, html = request(url)
    assert st == 200 and ("Продажа билетов" in html or "ИС «Продажа билетов»" in html), url
print(f"All {len(mvc_urls)} MVC pages rendered HTTP 200.")

# REST + Swagger
st, raw = request("/api/tickets/trains/1/sold-cost")
api_sold = json.loads(raw)
assert st == 200 and api_sold["totalCost"] == sold_rep["totalCost"]
st, raw = request("/swagger/v1/swagger.json")
assert st == 200 and len(json.loads(raw)["paths"]) >= 11
print("REST API and Swagger JSON verified OK.")
print("ALL CHECKS PASSED.")
