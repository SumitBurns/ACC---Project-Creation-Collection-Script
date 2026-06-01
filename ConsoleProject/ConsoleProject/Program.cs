using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

namespace AutodeskACCExporter
{
    class Program
    {
        // APS App Credentials
        private static string clientId = "EYFHi2gkzxPqNHNB0CpZdspbHuTiLI4QyEGEwvtVnlj0NZlo".Trim();
        private static string clientSecret = "9o3yNwzTG09B9ijk21ir6F19rOkUOPuTBiYIVzBHGl0Jcw4pPWF8MJCc4rKLd2Xy".Trim();

        // ACC Account Id
        //private static string accountId =
        //    "e3da6918-2919-4eb9-9a16-e4e3fd6915ae";

        static async Task Main(string[] args)
        {
            try
            {
                string token = await GetAccessToken();

                Console.WriteLine("Access Token Generated.");
                Console.WriteLine();

                await ExportAllProjects(token);

                Console.WriteLine();
                Console.WriteLine("Completed Successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR:");
                Console.WriteLine(ex.Message);
            }

            Console.ReadLine();
        }

        // Generate Bearer Token
        static async Task<string> GetAccessToken()
        {
            using (HttpClient client = new HttpClient())
            {
                string authUrl =
                    "https://developer.api.autodesk.com/authentication/v2/token";

                // Basic Auth
                string auth =
                    Convert.ToBase64String(
                        Encoding.ASCII.GetBytes(
                            $"{clientId}:{clientSecret}"));

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Basic", auth);

                // IMPORTANT
                var body = new Dictionary<string, string>
        {
            { "grant_type", "client_credentials" },
            { "scope", "data:read account:read account:write" }
        };

                var content =
                    new FormUrlEncodedContent(body);

                content.Headers.ContentType =
                    new MediaTypeHeaderValue(
                        "application/x-www-form-urlencoded");

                HttpResponseMessage response =
                    await client.PostAsync(authUrl, content);

                string result =
                    await response.Content.ReadAsStringAsync();

                Console.WriteLine(result);

                response.EnsureSuccessStatusCode();

                JObject obj = JObject.Parse(result);

                return obj["access_token"].ToString();
            }
        }

        // Export Projects To CSV
        static async Task ExportAllProjects(string token)
        {
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);

                List<ProjectInfo> allProjects =
                    new List<ProjectInfo>();

                // STEP 1 - Get All Hubs
                string hubsUrl =
                    "https://developer.api.autodesk.com/project/v1/hubs";

                HttpResponseMessage hubResponse =
                    await client.GetAsync(hubsUrl);

                string hubJson =
                    await hubResponse.Content.ReadAsStringAsync();

                JObject hubObj =
                    JObject.Parse(hubJson);

                JArray hubs =
                    (JArray)hubObj["data"];

                // STEP 2 - Loop Through Hubs
                foreach (var hub in hubs)
                {
                    string hubId =
                        hub["id"]?.ToString();

                    string hubName =
                        hub["attributes"]?["name"]?.ToString();

                    Console.WriteLine($"Hub: {hubName}");

                    // STEP 3 - Get Projects For Each Hub
                    string projectsUrl =
                        $"https://developer.api.autodesk.com/construction/admin/v1/accounts/{hubId}/projects";
                    int projectsFound=0;
                    bool firstProject = true;
                    while (!string.IsNullOrEmpty(projectsUrl))
                    {
                        HttpResponseMessage projectResponse =
                            await client.GetAsync(projectsUrl);

                        string projectJson =
                            await projectResponse.Content.ReadAsStringAsync();

                        JObject projectObj =
                            JObject.Parse(projectJson);

                        JArray projects =
                            (JArray)projectObj["results"];
                        projectsFound = projectsFound + projects.Count();

                        if (projects == null)
                            continue;

                       
                        // STEP 4 - Loop Through Projects
                        foreach (var item in projects)
                        {
                            ProjectInfo project =
                                new ProjectInfo
                                {
                                    HubName =
                        firstProject ? hubName : "",

                                    ProjectUid =
                                        item["id"]?.ToString(),

                                    ProjectName =
                                        item["name"]?.ToString(),

                                    ProjectNumber =
                                        item["jobNumber"]?.ToString(),

                                    StartDate =
                                        item["startDate"]?.ToString(),

                                    EndDate =
                                        item["endDate"]?.ToString(),

                                    ProjectStatus =
                                        item["status"]?.ToString(),

                                    CreationDate =
                                        item["createdAt"]?.ToString()
                                };

                            allProjects.Add(project);
                            firstProject = false;
                        }
                        projectsUrl = projectObj["pagination"]?["nextUrl"]?.ToString();
                    }
                    Console.WriteLine($"  Projects Found: {projectsFound}");
                }

                // STEP 5 - Generate CSV
                GenerateCsv(allProjects);
            }
        }

        // Generate CSV File
        static void GenerateCsv(List<ProjectInfo> projects)
        {
            StringBuilder csv =
                new StringBuilder();

            csv.AppendLine(
     "HubName," +
     "ProjectUid," +
     "ProjectNumber," +
     "ProjectName," +
     "ProjectStartDate," +
     "ProjectEndDate," +
     "TemplateUsed," +
     "CreationDate," +
     "CreatedByUser," +
     "ProjectStatus");

            foreach (var p in projects)
            {
                csv.AppendLine(
                    $"\"{p.HubName}\"," +
                    $"\"{p.ProjectUid}\"," +
                    $"\"{p.ProjectNumber}\"," +
                    $"\"{p.ProjectName}\"," +
                    $"\"{p.StartDate}\"," +
                    $"\"{p.EndDate}\"," +
                    $"\"{p.TemplateUsed}\"," +
                    $"\"{p.CreationDate}\"," +
                    $"\"{p.CreatedByUser}\"," +
                    $"\"{p.ProjectStatus}\"");
            }

            string filePath = "Projects.csv";

            System.IO.File.WriteAllText(filePath, csv.ToString());

            Console.WriteLine($"CSV Generated:");
            Console.WriteLine(Path.GetFullPath(filePath));

            Console.WriteLine($"Total Projects: {projects.Count}");
        }
    }

    public class ProjectInfo
        {
            public string HubId { get; set; }

            public string HubName { get; set; }
            public string HubAccountId { get; set; }

        public string ProjectUid { get; set; }

        public string ProjectNumber { get; set; }

        public string ProjectName { get; set; }

        public string StartDate { get; set; }

        public string EndDate { get; set; }

        public string TemplateUsed { get; set; }

        public string CreationDate { get; set; }

        public string CreatedByUser { get; set; }

        public string ProjectStatus { get; set; }
    }
}