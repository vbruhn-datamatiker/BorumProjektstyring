
using System.Text;
using System.Text.RegularExpressions;


namespace PostalRetriever
{
    class Program
    {
        // The raw text URL of the .sql file on GitHub
        private const string SqlRawUrl = "https://raw.githubusercontent.com/danielbahl/DK-Postnumre/master/postnumre.sql";



        static async System.Threading.Tasks.Task Main(string[] args)
        {
            Console.WriteLine("Fetching raw SQL script from GitHub...");

            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.UserAgent.ParseAdd("C#ConsoleApp-SqlParser");

                // Download the entire raw text of the .sql file
                string rawSqlContent = await client.GetStringAsync(SqlRawUrl);

                // Split the script into individual lines
                string[] lines = rawSqlContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                StringBuilder insertScriptBuilder = new StringBuilder();
                insertScriptBuilder.AppendLine("INSERT INTO [dbo].[PostalCodes] ([PostalCode], [City])");
                insertScriptBuilder.AppendLine("VALUES");

                // Regular Expression to isolate the numbers and text inside the brackets:
                // Looks for layouts like: ( 1,' Region Nordjylland',' Morsø Kommune', 7900,' Nykøbing M')
                Regex valueRowRegex = new Regex(@"\(\s*\d+\s*,\s*'[^']*'\s*,\s*'[^']*'\s*,\s*(\d+)\s*,\s*'([^']*)'\s*\)");

                int recordCount = 0;
                var valuesList = new System.Collections.Generic.List<string>();
                // Tracks zip codes we've already added to prevent Primary Key crashes
                var seenPostalCodes = new System.Collections.Generic.HashSet<string>();

                foreach (var line in lines)
                {
                    // Look strictly for rows containing data values
                    if (line.Trim().StartsWith("(") && !line.Contains("CREATE TABLE"))
                    {
                        var match = valueRowRegex.Match(line);
                        if (match.Success)
                        {
                            string postalCode = match.Groups[1].Value.Trim();
                            // Clean spaces and escape single quotes for SQL safety
                            string city = match.Groups[2].Value.Trim().Replace("'", "''");

                            // Only add this zip code if we haven't encountered it yet
                            if (!seenPostalCodes.Contains(postalCode))
                            {
                                seenPostalCodes.Add(postalCode);

                                // Build standard Unicode compliant safe insert value
                                valuesList.Add($"    ('{postalCode}', N'{city}')");
                                recordCount++;
                            }
                        }
                    }
                }

                if (recordCount == 0)
                {
                    Console.WriteLine("Could not extract any data rows from the source layout.");
                    return;
                }

                // Join all generated strings with commas and close with a semicolon
                insertScriptBuilder.Append(string.Join(",\n", valuesList));
                insertScriptBuilder.AppendLine(";");

                string finalQuery = insertScriptBuilder.ToString();
                Console.WriteLine($"Successfully extracted and formatted {recordCount} records from the source file!\n");

                Console.WriteLine("--- TARGET T-SQL PREVIEW ---");
                Console.WriteLine(finalQuery.Substring(0, 420) + "\n...\n" + finalQuery.Substring(finalQuery.Length - 150));

                // Optional: Automatically output to a local script file
                await System.IO.File.WriteAllTextAsync("DanishPostalCodes.sql", finalQuery, Encoding.UTF8);
                Console.WriteLine("\nSaved complete query to 'DanishPostalCodes.sql'");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.ResetColor();
            }
        }
    }
}

