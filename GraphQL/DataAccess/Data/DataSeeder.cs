using GraphQL.DataAccess.Entity;

namespace GraphQL.DataAccess.Data
{
    public static class DataSeeder
    {
        public static void SeedData(AppDbContext db)
        {
            db.Database.EnsureCreated();

            if (db.Trains.Any())
            {
                return;
            }

            var today = DateTime.UtcNow.Date;

            var trains = new List<Train>
            {
                new() { Number = "004К", Name = "«Калининград — Москва»", RouteFrom = "Калининград", RouteTo = "Москва", DepartureTime = today.AddDays(4).AddHours(18), ArrivalTime = today.AddDays(6).AddHours(10) },
                new() { Number = "024А", Name = "«Москва — Санкт-Петербург»", RouteFrom = "Москва", RouteTo = "Санкт-Петербург", DepartureTime = today.AddDays(2).AddHours(19), ArrivalTime = today.AddDays(3).AddHours(8) },
                new() { Number = "097Э", Name = "«Санкт-Петербург — Калининград»", RouteFrom = "Санкт-Петербург", RouteTo = "Калининград", DepartureTime = today.AddDays(7).AddHours(14), ArrivalTime = today.AddDays(9).AddHours(9) },
                new() { Number = "045М", Name = "«Москва — Воронеж»", RouteFrom = "Москва", RouteTo = "Воронеж", DepartureTime = today.AddDays(1).AddHours(9), ArrivalTime = today.AddDays(1).AddHours(19) }
            };
            db.Trains.AddRange(trains);
            db.SaveChanges();

            var carriagePlans = new (string Type, int Seats, decimal BasePrice)[][]
            {
                new[] { ("СВ", 16, 9800m), ("Купе", 32, 6200m), ("Купе", 32, 5900m), ("Плацкарт", 48, 3700m) },
                new[] { ("СВ", 16, 7600m), ("Купе", 32, 4800m), ("Плацкарт", 48, 2900m) },
                new[] { ("Купе", 32, 6700m), ("Купе", 32, 6400m), ("Плацкарт", 48, 4100m) },
                new[] { ("Купе", 24, 3200m), ("Плацкарт", 36, 2100m), ("Плацкарт", 36, 1950m) }
            };

            var sellers = new List<Seller>
            {
                new() { FullName = "Смирнова Ольга Викторовна", PersonnelNumber = "П-101", Position = "Кассир билетный", Phone = "+7 (4012) 45-10-01", Email = "smirnova@railway.local" },
                new() { FullName = "Козлов Дмитрий Сергеевич", PersonnelNumber = "П-102", Position = "Кассир билетный", Phone = "+7 (4012) 45-10-02", Email = "kozlov@railway.local" },
                new() { FullName = "Васильева Анна Петровна", PersonnelNumber = "П-103", Position = "Старший кассир", Phone = "+7 (4012) 45-10-03", Email = "vasilieva@railway.local" },
                new() { FullName = "Новиков Игорь Олегович", PersonnelNumber = "П-104", Position = "Оператор агентства", Phone = "+7 (4012) 45-10-04", Email = "novikov@railway.local" },
                new() { FullName = "Морозова Елена Андреевна", PersonnelNumber = "П-105", Position = "Кассир билетный", Phone = "+7 (4012) 45-10-05", Email = "morozova@railway.local" }
            };
            db.Sellers.AddRange(sellers);

            var fullNames = new[]
            {
                "Иванов Алексей Сергеевич", "Петрова Мария Ивановна", "Сидоров Андрей Павлович",
                "Кузнецова Екатерина Олеговна", "Соколов Максим Дмитриевич", "Попова Наталья Викторовна",
                "Лебедев Артём Валерьевич", "Крылова Светлана Игоревна", "Николаев Павел Андреевич",
                "Орлова Татьяна Романовна", "Захаров Виктор Николаевич", "Белова Юлия Евгеньевна",
                "Тарасов Роман Сергеевич", "Медведева Полина Алексеевна", "Белов Кирилл Вадимович",
                "Жукова Дарья Михайловна", "Титов Егор Александрович", "Семёнова Ольга Денисовна",
                "Баранов Константин Юрьевич", "Фролова Вероника Павловна", "Орлов Никита Ильич",
                "Киселёва Алёна Максимовна", "Макаров Владислав Русланович", "Зайцева Ирина Геннадьевна",
                "Громов Станислав Витальевич", "Данилова Евгения Борисовна", "Романов Денис Аркадьевич",
                "Савельева Ксения Антоновна", "Корнеев Тимур Вадимович", "Фомина Алина Руслановна"
            };
            var cities = new[] { "Калининград", "Москва", "Санкт-Петербург", "Воронеж", "Гданьск", "Самара" };

            var passengers = new List<Passenger>();
            for (int i = 0; i < fullNames.Length; i++)
            {
                passengers.Add(new Passenger
                {
                    FullName = fullNames[i],
                    DateOfBirth = new DateTime(1960 + (i * 7) % 42, 1 + (i * 3) % 12, 1 + (i * 5) % 28),
                    Passport = $"{2100 + i} {100000 + i * 137:000000}",
                    Gender = i % 2 == 0 ? "Мужской" : "Женский",
                    Phone = $"+7 (9{10 + i % 80}) {200 + i:000}-{10 + i:00}-{20 + i:00}",
                    Email = $"passenger{i + 1}@example.com",
                    Address = $"г. {cities[i % cities.Length]}, ул. Ленина, д. {1 + i}, кв. {10 + i}"
                });
            }
            db.Passengers.AddRange(passengers);
            db.SaveChanges();

            int sequence = 0;
            for (int t = 0; t < trains.Count; t++)
            {
                var train = trains[t];
                var usedPassengerIds = new HashSet<int>();
                var plan = carriagePlans[t];

                for (int c = 0; c < plan.Length; c++)
                {
                    var (type, seatsCount, basePrice) = plan[c];
                    var carriage = new Carriage
                    {
                        TrainId = train.Id,
                        Number = c + 1,
                        Type = type
                    };
                    db.Carriages.Add(carriage);

                    for (int seat = 1; seat <= seatsCount; seat++)
                    {
                        sequence++;
                        int hash = (t + 3) * 131 + (c + 1) * 37 + seat * 11;
                        bool forceSold = t == 0 && c == 0 && seat == 1;
                        bool forceFree = (t == 0 && c == 0 && seat == 2) || (t == 0 && c == 1 && seat == 5);
                        bool isSold = forceSold || (!forceFree && hash % 5 < 2);

                        Passenger? passenger = null;
                        Seller? seller = null;
                        DateTime? soldAt = null;

                        if (isSold)
                        {
                            int candidate = (hash + sequence) % passengers.Count;
                            int guard = 0;
                            while (usedPassengerIds.Contains(passengers[candidate].Id) && guard < passengers.Count)
                            {
                                candidate = (candidate + 1) % passengers.Count;
                                guard++;
                            }
                            if (!usedPassengerIds.Contains(passengers[candidate].Id))
                            {
                                usedPassengerIds.Add(passengers[candidate].Id);
                                passenger = passengers[candidate];
                                seller = sellers[hash % sellers.Count];
                                soldAt = today.AddDays(-(hash % 28)).AddHours(8 + hash % 12);
                            }
                        }

                        db.Tickets.Add(new Ticket
                        {
                            TrainId = train.Id,
                            Carriage = carriage,
                            SeatNumber = seat,
                            Price = basePrice - (seat % 6) * 150m,
                            Passenger = passenger,
                            PassengerId = passenger?.Id,
                            Seller = seller,
                            SellerId = seller?.Id,
                            SoldAt = soldAt
                        });
                    }
                }
            }

            db.SaveChanges();
        }
    }
}
