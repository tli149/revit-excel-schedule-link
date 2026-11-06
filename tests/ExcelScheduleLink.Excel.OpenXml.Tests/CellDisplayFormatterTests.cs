using System;
using System.Globalization;
using ExcelScheduleLink.Excel.OpenXml.Internal;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    [Collection("CultureSensitive")]
    public class CellDisplayFormatterTests
    {
        private static RawCell Number(double value, string formatCode)
        {
            return new RawCell
            {
                Kind = RawCellKind.Number,
                Raw = value.ToString("R", CultureInfo.InvariantCulture),
                NumFmtId = formatCode == null ? 0 : 164,
                FormatCode = formatCode
            };
        }

        private static string Fmt(double value, string formatCode, bool date1904 = false)
        {
            return CellDisplayFormatter.Format(Number(value, formatCode), date1904);
        }

        private static string FmtBuiltin(double value, int numFmtId, bool date1904 = false)
        {
            return CellDisplayFormatter.Format(new RawCell
            {
                Kind = RawCellKind.Number,
                Raw = value.ToString("R", CultureInfo.InvariantCulture),
                NumFmtId = numFmtId,
                FormatCode = null
            }, date1904);
        }

        // ---- Core numeric formats ----

        [Theory]
        [InlineData(1234.567, "0", "1235")]                  // integer
        [InlineData(1234.567, "0.00", "1234.57")]            // decimals
        [InlineData(1234567.89, "#,##0", "1,234,568")]       // thousands separator
        [InlineData(1234567.89, "#,##0.00", "1,234,567.89")] // thousands + decimals
        [InlineData(0.1235, "0%", "12%")]                    // percent
        [InlineData(0.1235, "0.00%", "12.35%")]              // percent + decimals
        [InlineData(123, "00000", "00123")]                  // leading zeros
        [InlineData(2469.134, "#,##0.00", "2,469.13")]       // formula cached value equivalent
        [InlineData(-12.3, "0.00", "-12.30")]                // negative
        [InlineData(-42, "0000", "-0042")]                   // negative + leading zeros
        public void Numeric_Formats(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Theory]
        [InlineData(2469.134, "2469.134")]
        [InlineData(1235, "1235")]
        [InlineData(0.5, "0.5")]
        [InlineData(-3.25, "-3.25")]
        public void General_TrimsTrailingZeros(double value, string expected)
        {
            Assert.Equal(expected, Fmt(value, null));
        }

        // ---- Dates and times ----

        [Fact]
        public void Date_CustomJapaneseStyle()
        {
            double serial = new DateTime(2026, 6, 10).ToOADate();
            Assert.Equal("2026/6/10", Fmt(serial, "yyyy/m/d"));
        }

        [Fact]
        public void Date_BuiltinUsStyle()
        {
            double serial = new DateTime(2026, 6, 10).ToOADate();
            Assert.Equal("6/10/2026", Fmt(serial, "m/d/yyyy"));
        }

        [Fact]
        public void BuiltinDateTimeIds_UseCultureOnlyForLocalizedBuiltIns()
        {
            DateTime value = new DateTime(2026, 6, 10, 13, 45, 7);
            foreach (string cultureName in new[] { "en-US", "ja-JP" })
            {
                CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
                using (new TestCultureScope(culture))
                {
                    double serial = value.ToOADate();

                    foreach (int id in new[] { 14, 15, 16, 17, 18, 19, 20, 21, 22, 45, 47 })
                    {
                        string expected;
                        if (id == 14)
                        {
                            expected = value.ToString(
                                culture.DateTimeFormat.ShortDatePattern, culture);
                        }
                        else if (id == 22)
                        {
                            expected = value.ToString(
                                culture.DateTimeFormat.ShortDatePattern + " "
                                    + culture.DateTimeFormat.ShortTimePattern,
                                culture);
                        }
                        else
                        {
                            string pattern = BuiltinNetPattern(id);
                            Assert.NotNull(pattern);
                            expected = value.ToString(pattern, CultureInfo.InvariantCulture);
                        }
                        Assert.Equal(expected, FmtBuiltin(serial, id));
                    }
                }
            }
        }

        private static string BuiltinNetPattern(int id)
        {
            switch (id)
            {
                case 15: return "d-MMM-yy";
                case 16: return "d-MMM";
                case 17: return "MMM-yy";
                case 18: return "h:mm tt";
                case 19: return "h:mm:ss tt";
                case 20: return "H:mm";
                case 21: return "H:mm:ss";
                case 45:
                case 47: return "mm:ss";
                default: return null;
            }
        }

        [Fact]
        public void BuiltinDateTimeIds_OnlyLocalizedIdsChangeWithCulture()
        {
            DateTime value = new DateTime(2026, 6, 10, 13, 45, 0);
            string enDate;
            string enDateTime;
            string enTime;
            string enAmPm;
            using (new TestCultureScope("en-US"))
            {
                enDate = FmtBuiltin(value.ToOADate(), 14);
                enDateTime = FmtBuiltin(value.ToOADate(), 22);
                enTime = FmtBuiltin(value.ToOADate(), 20);
                enAmPm = FmtBuiltin(value.ToOADate(), 18);
            }
            using (new TestCultureScope("ja-JP"))
            {
                string jaDate = FmtBuiltin(value.ToOADate(), 14);
                string jaDateTime = FmtBuiltin(value.ToOADate(), 22);
                string jaTime = FmtBuiltin(value.ToOADate(), 20);
                string jaAmPm = FmtBuiltin(value.ToOADate(), 18);

                Assert.NotEqual(enDate, jaDate);
                Assert.NotEqual(enDateTime, jaDateTime);
                Assert.Equal(enTime, jaTime);
                Assert.Equal(enAmPm, jaAmPm);
            }

            Assert.Equal("13:45", enTime);
            Assert.Equal("1:45 PM", enAmPm);
        }

        [Fact]
        public void Time_24Hour()
        {
            double serial = new DateTime(2026, 6, 10, 13, 45, 0).ToOADate();
            Assert.Equal("13:45", Fmt(serial, "h:mm"));
        }

        [Fact]
        public void Time_FractionOnlySerial()
        {
            // Time-only cell (serial value < 1)
            double serial = 13.75 / 24.0; // 13:45
            Assert.Equal("13:45", Fmt(serial, "h:mm"));
        }

        [Fact]
        public void Time_12Hour_AmPm()
        {
            double serial = new DateTime(2026, 6, 10, 13, 45, 0).ToOADate();
            Assert.Equal("1:45 PM", Fmt(serial, "h:mm AM/PM"));
        }

        [Fact]
        public void DateTime_Combined()
        {
            double serial = new DateTime(2026, 6, 10, 13, 45, 0).ToOADate();
            Assert.Equal("6/10/2026 13:45", Fmt(serial, "m/d/yyyy h:mm"));
        }

        [Fact]
        public void MinutesSeconds_MDisambiguation()
        {
            double serial = new DateTime(2026, 6, 10, 13, 45, 7).ToOADate();
            Assert.Equal("45:07", Fmt(serial, "mm:ss"));
        }

        [Fact]
        public void Date_1904System()
        {
            // 1904-system serial values are 1462 days smaller than 1900-system ones
            double serial = new DateTime(2026, 6, 10).ToOADate() - 1462.0;
            Assert.Equal("2026/6/10", Fmt(serial, "yyyy/m/d", date1904: true));
        }

        [Theory]
        [InlineData(1.0E10)]
        [InlineData(-1.0E10)]
        public void OutOfRangeDateSerial_FallsBackToGeneral(double serial)
        {
            string formatted = Fmt(serial, "m/d/yyyy");

            Assert.IsType<string>(formatted);
            Assert.Equal(CellDisplayFormatter.GeneralString(serial), formatted);
        }

        // ---- Text / boolean / error ----

        [Fact]
        public void Text_PassThrough()
        {
            // Intentional CJK test data: verify Unicode text passes through unchanged.
            var cell = new RawCell { Kind = RawCellKind.Text, Raw = "日本語テキスト ABC123" };
            Assert.Equal("日本語テキスト ABC123", CellDisplayFormatter.Format(cell, false));
        }

        [Theory]
        [InlineData("1", "TRUE")]
        [InlineData("0", "FALSE")]
        public void Boolean_Formats(string raw, string expected)
        {
            var cell = new RawCell { Kind = RawCellKind.Boolean, Raw = raw };
            Assert.Equal(expected, CellDisplayFormatter.Format(cell, false));
        }

        [Fact]
        public void Error_PassThrough()
        {
            var cell = new RawCell { Kind = RawCellKind.Error, Raw = "#DIV/0!" };
            Assert.Equal("#DIV/0!", CellDisplayFormatter.Format(cell, false));
        }

        [Fact]
        public void Empty_ReturnsEmptyString()
        {
            Assert.Equal(string.Empty, CellDisplayFormatter.Format(new RawCell(), false));
        }

        // ---- Custom numeric formats with unit literals ----

        [Theory]
        [InlineData(12.345, "0.0 \"A\"", "12.3 A")]
        [InlineData(12.345, "0.00 \"kVA\"", "12.35 kVA")]
        [InlineData(1234.0, "0 \"CFM\"", "1234 CFM")]
        [InlineData(12.3, "0.0 \"GPM\"", "12.3 GPM")]
        [InlineData(-5.0, "0.0 \"A\"", "-5.0 A")]
        [InlineData(1234.5, "0.00\"kg\"", "1234.50kg")]   // suffix with no space
        [InlineData(1234.56, "\"$\"#,##0.00", "$1,234.56")] // currency prefix
        [InlineData(-1234.56, "\"$\"#,##0.00", "-$1,234.56")]
        public void UnitLiteral_Formats(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        // ---- Fraction formats ----

        [Theory]
        [InlineData(1.5, "# ?/?", "1 1/2")]
        [InlineData(0.5, "# ?/?", "1/2")]
        [InlineData(2.0, "# ?/?", "2")]
        [InlineData(2.25, "# ?/?", "2 1/4")]
        [InlineData(-1.5, "# ?/?", "-1 1/2")]
        [InlineData(0.0, "# ?/?", "0")]
        [InlineData(2.7, "# ??/??", "2 7/10")]
        [InlineData(1.25, "# ??/??", "1 1/4")]
        [InlineData(3.125, "# ??/??", "3 1/8")]
        [InlineData(1.5, "?/?", "3/2")]               // improper fraction
        public void Fraction_Formats(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Fact]
        public void FractionWithTooManyDenominatorPlaceholdersFallsBackToGeneral()
        {
            const string longFormat = "# ????????/????????";

            Assert.Equal(CellDisplayFormatter.GeneralString(1.2345), Fmt(1.2345, longFormat));
        }

        [Theory]
        [InlineData(12, "0")]
        [InlineData(13, "0.00")]
        public void Builtin_FractionIds(int id, string notFraction)
        {
            // Built-in fraction ids 12 (# ?/?) and 13 (# ??/??) resolve to codes,
            // and must not collapse into the plain numeric neighbours.
            Assert.NotNull(CellDisplayFormatter.BuiltinFormatCode(id));
            Assert.Contains("/", CellDisplayFormatter.BuiltinFormatCode(id));
            Assert.NotEqual(notFraction, CellDisplayFormatter.BuiltinFormatCode(id));
        }

        // ---- Fallback (unsupported formats) ----

        [Theory]
        [InlineData("0.00E+00")]          // scientific
        public void Unsupported_FallsBackToGeneral(string code)
        {
            Assert.Equal("1234.5", Fmt(1234.5, code));
        }

        [Fact]
        public void TextFormat_AtSign_OnNumber_FallsBackToGeneral()
        {
            Assert.Equal("123.4", Fmt(123.4, "@"));
        }

        [Fact]
        public void NumberWithUnparsableRaw_ReturnsRaw()
        {
            var cell = new RawCell { Kind = RawCellKind.Number, Raw = "not-a-number" };
            Assert.Equal("not-a-number", CellDisplayFormatter.Format(cell, false));
        }

        // ---- Built-in numFmtId resolution ----

        [Theory]
        [InlineData(1, "0")]
        [InlineData(4, "#,##0.00")]
        [InlineData(9, "0%")]
        [InlineData(15, "d-mmm-yy")]
        [InlineData(20, "h:mm")]
        [InlineData(49, "@")]
        public void BuiltinFormatCodes_Resolved(int id, string expected)
        {
            Assert.Equal(expected, CellDisplayFormatter.BuiltinFormatCode(id));
        }

        [Fact]
        public void Builtin_General_IsNull()
        {
            Assert.Null(CellDisplayFormatter.BuiltinFormatCode(0));
        }

        [Fact]
        public void BuiltinId_UsedWhenNoCustomCode()
        {
            var cell = new RawCell
            {
                Kind = RawCellKind.Number,
                Raw = "0.1235",
                NumFmtId = 10, // 0.00%
                FormatCode = null
            };
            Assert.Equal("12.35%", CellDisplayFormatter.Format(cell, false));
        }

        // ---- Bracket-aware elapsed, currency, and tag formats ----

        [Theory]
        [InlineData(1.5, "[h]:mm", "36:00")]
        [InlineData(8.5 / 24.0, "[h]:mm", "8:30")]
        [InlineData(1.5, "[h]:mm:ss", "36:00:00")]
        [InlineData(3.0 / 24.0, "[hh]:mm", "03:00")]
        [InlineData(100.0, "[h]:mm", "2400:00")]
        [InlineData(0.0, "[h]:mm", "0:00")]
        [InlineData(1.0 / 1440.0, "[mm]:ss", "01:00")]
        [InlineData(2.5 / 24.0, "[m]", "150")]
        [InlineData(1.0 / 1440.0, "[s]", "60")]
        [InlineData(1.5, "[h]:m", "36:0")]
        [InlineData(1.5, "[H]:MM", "36:00")]
        public void ElapsedTime_Formats(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Fact]
        public void ElapsedTime_RoundsToWholeSecondsBeforeFormatting()
        {
            Assert.Equal("10:29", Fmt(37799.0 / 86400.0, "[h]:mm"));
            Assert.Equal("1:00:01", Fmt(3600.6 / 86400.0, "[h]:mm:ss"));
        }

        [Theory]
        [InlineData(1.5, "[Red][h]:mm", "36:00")]
        [InlineData(1.5, "[$-411][h]:mm", "36:00")]
        public void ElapsedTime_IgnoresRemovedTags(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Fact]
        public void ElapsedTime_NegativeFallsBackToGeneral()
        {
            const double value = -1.5;
            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, "[h]:mm"));
        }

        [Theory]
        [InlineData("[h]:mm AM/PM")]
        [InlineData("d [h]:mm")]
        [InlineData("[h]:mm:ss.00")]
        [InlineData("[h]:mm \"hrs\"")]
        [InlineData("[h]:[mm]")]
        [InlineData("[h] mm")]
        [InlineData("[mm]:hh")]
        [InlineData("[h]:ss")]
        public void UnsupportedElapsedTime_FallsBackToGeneral(string code)
        {
            const double value = 1.5;
            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, code));
        }

        [Fact]
        public void BuiltinElapsedTimeId46_ResolvesAndFormats()
        {
            Assert.Equal("[h]:mm:ss", CellDisplayFormatter.BuiltinFormatCode(46));
            Assert.Equal("36:00:00", FmtBuiltin(1.5, 46));
        }

        [Theory]
        [InlineData(1500.0, "[$¥-411]#,##0", "¥1,500")]
        [InlineData(-1500.0, "[$¥-411]#,##0", "-¥1,500")]
        [InlineData(1234.5, "#,##0.00 [$€-407]", "1,234.50 €")]
        [InlineData(1234.5, "[$USD] #,##0.00", "USD 1,234.50")]
        public void CurrencyTags_FormatsSymbols(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Fact]
        public void LocaleOnlyTags_AreRemoved()
        {
            Assert.Equal(Fmt(1500.0, "#,##0"), Fmt(1500.0, "[$-411]#,##0"));

            double serial = new DateTime(2026, 6, 10).ToOADate();
            Assert.Equal(
                Fmt(serial, "yyyy/m/d"),
                Fmt(serial, "[$-411]yyyy/m/d"));
        }

        [Theory]
        [InlineData(12.34, "[Red]0.0", "12.3")]
        [InlineData(12.34, "[Color10]0.0", "12.3")]
        [InlineData(-1.0, "0.00;[Red]-0.00", "-1.00")]
        public void ColorTags_AreRemoved_AndFirstSectionRemainsCompatible(
            double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Theory]
        [InlineData(12.34, "0.0 \"[kW]\"", "12.3 [kW]")]
        [InlineData(12.34, @"0.0 \[kW\]", "12.3 [kW]")]
        public void LiteralBrackets_AreKept(double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Theory]
        [InlineData(12.345, "[>=1000]#,##0")]
        [InlineData(5.0, "[<0]0.0;0.00")]
        [InlineData(12.345, "[>=1000]#,##0;0.00")]
        public void Conditions_FallBackToGeneral(double value, string code)
        {
            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, code));
        }

        [Theory]
        [InlineData("[Foo]0.0")]
        [InlineData("[h:mm")]
        [InlineData("[]0.0")]
        public void UnknownOrBrokenBrackets_FallBackToGeneral(string code)
        {
            const double value = 12.345;
            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, code));
        }

        [Fact]
        public void DbNumTags_AreRemoved()
        {
            Assert.Equal("12.3", Fmt(12.34, "[DBNum1]0.0"));
        }

        [Theory]
        [InlineData(" [h]:mm")]
        [InlineData("[h]:mm ")]
        [InlineData(" [h]:mm ")]
        public void ElapsedTime_OuterSpacesAreTrimmed(string code)
        {
            Assert.Equal("36:00", Fmt(1.5, code));
        }

        [Fact]
        public void StrayClosingBracket_FallsBackToGeneral()
        {
            const double value = 12.345;
            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, "0.0]"));
        }

        [Theory]
        [InlineData(5.0 / 86400.0, "[ss]", "05")]
        [InlineData(5.0 / 1440.0, "[mm]", "05")]
        [InlineData(61.0 / 86400.0, "[m]:s", "1:1")]
        public void ElapsedTime_AdditionalUnitShapes(
            double value, string code, string expected)
        {
            Assert.Equal(expected, Fmt(value, code));
        }

        [Fact]
        public void ElapsedTime_HalfSecondCarriesIntoLargerUnits()
        {
            Assert.Equal("60:00", Fmt(3599.5 / 86400.0, "[m]:ss"));
            Assert.Equal("1:00:00", Fmt(3599.5 / 86400.0, "[h]:mm:ss"));
            Assert.Equal("1:00:01", Fmt(3600.5 / 86400.0, "[h]:mm:ss"));
        }

        [Fact]
        public void ElapsedTime_Ignores1904DateSystem()
        {
            Assert.Equal("36:00", Fmt(1.5, "[h]:mm", date1904: true));
        }

        [Fact]
        public void ColorTags_DoNotBreakFractionFormats()
        {
            Assert.Equal("1 1/2", Fmt(1.5, "[Red]# ?/?"));
        }

        [Fact]
        public void LocaleOnlyTags_DoNotChangeAmPmTimeFormats()
        {
            Assert.Equal("6:00 PM", Fmt(0.75, "h:mm AM/PM"));
            Assert.Equal("6:00 PM", Fmt(0.75, "[$-409]h:mm AM/PM"));
        }

        [Fact]
        public void CurrencySymbolsRequiringEscapes_FallBackToGeneral()
        {
            const double value = 12.345;
            Assert.Equal(
                CellDisplayFormatter.GeneralString(value),
                Fmt(value, "[$a\\b-411]0"));
        }

        [Fact]
        public void NaNWithElapsedFormat_FallsBackToGeneral()
        {
            Assert.Equal("NaN", Fmt(double.NaN, "[h]:mm"));
        }

        [Fact]
        public void FormatContainingInternalElapsedMarker_FallsBackToGeneral()
        {
            const double value = 1.5;
            const char marker = '\u0002';
            string code = marker + "[h]:mm";

            Assert.Equal(CellDisplayFormatter.GeneralString(value), Fmt(value, code));
        }
    }
}
