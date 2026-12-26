using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace BSM317
{
    // =========================================================================
    // Host: Temel komut satiri (CLI) ozellikleri (tum uygulamalarin ortak tabani)
    // =========================================================================
    public class Host
    {
        protected string ipAddress;
        protected volatile bool isRunning;
        protected readonly object consoleLock = new object();

        public Host(string initialIp)
        {
            this.ipAddress = initialIp;
            this.isRunning = false;
        }

        public string IpAddress
        {
            get { return this.ipAddress; }
        }

        // Konsola thread-safe olay mesaji yazar ve prompt'u yeniden gosterir
        protected void LogEvent(string message)
        {
            lock (consoleLock)
            {
                Console.WriteLine();
                Console.WriteLine(message);
                if (isRunning)
                {
                    Console.Write(">");
                }
            }
        }

        // Host komutlarini isler: show ip, echo <message>, exit, quit
        // Donus degeri: true => oturum/uygulama devam eder, false => cikis istendi
        protected virtual bool ExecuteCommand(string input, out string response)
        {
            response = "";
            if (input == null)
            {
                return true;
            }

            string trimmed = input.Trim();
            if (trimmed.Length == 0)
            {
                return true;
            }

            string lower = trimmed.ToLowerInvariant();

            if (lower == "show ip")
            {
                response = this.ipAddress;
                return true;
            }

            if (lower == "echo")
            {
                response = "";
                return true;
            }

            if (lower.StartsWith("echo "))
            {
                response = trimmed.Substring(5);
                return true;
            }

            if (lower == "exit" || lower == "quit")
            {
                response = "Bye";
                return false;
            }

            response = "Unknown command: " + trimmed;
            return true;
        }

        // Yerel konsol komut dongusu
        public void RunConsoleLoop()
        {
            while (isRunning)
            {
                lock (consoleLock)
                {
                    Console.Write(">");
                }

                string line = Console.ReadLine();
                if (line == null)
                {
                    break;
                }

                string trimmed = line.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                string response;
                bool keepRunning = ExecuteCommand(trimmed, out response);
                if (!keepRunning)
                {
                    Stop();
                    break;
                }

                if (response.Length > 0)
                {
                    lock (consoleLock)
                    {
                        Console.WriteLine(response);
                    }
                }
            }
        }

        public virtual void Stop()
        {
            isRunning = false;
        }
    }

    // =========================================================================
    // StaticHost: Sabit IP adresini .conf dosyasindan veya CLI argumanindan alir
    // =========================================================================
    public class StaticHost : Host
    {
        protected int port;

        public StaticHost(string defaultIp, int defaultPort, string configFile, string[] args)
            : base(defaultIp)
        {
            this.port = defaultPort;
            LoadConfig(configFile);
            ApplyCommandLineArgs(args);
        }

        public int Port
        {
            get { return this.port; }
        }

        // Konfigurasyon dosyasindan ip ve port degerlerini okur (key=value bicimi)
        protected void LoadConfig(string configFile)
        {
            if (string.IsNullOrEmpty(configFile) || !File.Exists(configFile))
            {
                return;
            }

            string[] lines = File.ReadAllLines(configFile);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                {
                    continue;
                }

                int eqIndex = line.IndexOf('=');
                if (eqIndex <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eqIndex).Trim().ToLowerInvariant();
                string value = line.Substring(eqIndex + 1).Trim();

                if (key == "ip" && IsValidIp(value))
                {
                    this.ipAddress = value;
                }
                else if (key == "port")
                {
                    int parsedPort;
                    if (int.TryParse(value, out parsedPort) && parsedPort > 0 && parsedPort <= 65535)
                    {
                        this.port = parsedPort;
                    }
                }
            }
        }

        // Komut satiri argumanlari ile IP (ve istege bagli olarak port) gecersiz kilinir
        protected void ApplyCommandLineArgs(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return;
            }

            if (IsValidIp(args[0]))
            {
                this.ipAddress = args[0].Trim();
            }

            if (args.Length >= 2)
            {
                int parsedPort;
                if (int.TryParse(args[1], out parsedPort) && parsedPort > 0 && parsedPort <= 65535)
                {
                    this.port = parsedPort;
                }
            }
        }

        private static bool IsValidIp(string text)
        {
            IPAddress parsed;
            return IPAddress.TryParse(text, out parsed);
        }
    }

    // =========================================================================
    // TELNETServer: RFC 854 temel TELNET sunucusu + RFC 857 ECHO secenegi
    // =========================================================================
    public class TELNETServer : StaticHost
    {
        // RFC 854 TELNET protokol kontrol baytlari
        private const byte IAC  = 255; // 0xFF - Interpret As Command
        private const byte DONT = 254; // 0xFE
        private const byte DO   = 253; // 0xFD
        private const byte WONT = 252; // 0xFC
        private const byte WILL = 251; // 0xFB
        private const byte SB   = 250; // 0xFA - Subnegotiation Begin
        private const byte SE   = 240; // 0xF0 - Subnegotiation End

        // RFC 857 ECHO secenegi (desteklenen tek secenek)
        private const byte OPT_ECHO = 1; // 0x01

        private TcpListener listener;
        private Thread acceptThread;
        private readonly List<TcpClient> activeClients = new List<TcpClient>();
        private readonly object clientsLock = new object();

        public TELNETServer(string[] args)
            : base("127.0.0.1", 23, "TELNETServer.conf", args)
        {
        }

        public void Start()
        {
            IPAddress bindAddress = IPAddress.Parse(this.ipAddress);
            listener = new TcpListener(bindAddress, this.port);
            listener.Start();
            isRunning = true;

            Console.WriteLine(string.Format("TELNET listening on {0}:{1}", this.ipAddress, this.port));

            acceptThread = new Thread(new ThreadStart(AcceptLoop));
            acceptThread.IsBackground = true;
            acceptThread.Start();
        }

        public override void Stop()
        {
            isRunning = false;

            if (listener != null)
            {
                try
                {
                    listener.Stop();
                }
                catch
                {
                }
            }

            lock (clientsLock)
            {
                for (int i = 0; i < activeClients.Count; i++)
                {
                    try
                    {
                        activeClients[i].Close();
                    }
                    catch
                    {
                    }
                }
                activeClients.Clear();
            }
        }

        private void AcceptLoop()
        {
            while (isRunning)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();

                    lock (clientsLock)
                    {
                        activeClients.Add(client);
                    }

                    Thread clientThread = new Thread(new ParameterizedThreadStart(HandleClient));
                    clientThread.IsBackground = true;
                    clientThread.Start(client);
                }
                catch (SocketException)
                {
                    if (!isRunning)
                    {
                        break;
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (isRunning)
                    {
                        LogEvent("TELNET accept error: " + ex.Message);
                    }
                }
            }
        }

        private void HandleClient(object obj)
        {
            TcpClient client = (TcpClient)obj;
            string clientEndpoint = "unknown";

            try
            {
                if (client.Client != null && client.Client.RemoteEndPoint != null)
                {
                    clientEndpoint = client.Client.RemoteEndPoint.ToString();
                }

                LogEvent(string.Format("Accepted {0} on {1}:{2}", clientEndpoint, this.ipAddress, this.port));

                NetworkStream stream = client.GetStream();

                // Istemciye ECHO secenegini teklif et (IAC WILL ECHO).
                // Istemci IAC DO ECHO ile kabul ederse yanki etkinlesir;
                // IAC DONT ECHO gonderirse yanki kapatilir.
                bool echoOffered = true;
                bool echoEnabled = false;
                SendTelnetCommand(stream, WILL, OPT_ECHO);

                // Istemciye ilk prompt'u gonder
                SendText(stream, ">");

                StringBuilder lineBuffer = new StringBuilder();
                bool skipNextLfOrNull = false;

                while (isRunning && client.Connected)
                {
                    int b = stream.ReadByte();
                    if (b == -1)
                    {
                        break;
                    }

                    byte current = (byte)b;

                    // TELNET IAC komut dizisi isleme (RFC 854)
                    if (current == IAC)
                    {
                        if (!HandleTelnetCommand(stream, ref echoOffered, ref echoEnabled))
                        {
                            break;
                        }
                        continue;
                    }

                    // RFC 854 NVT satir sonu: CR+LF veya CR+NUL geldiginde ikinci bayti atla
                    if (skipNextLfOrNull)
                    {
                        skipNextLfOrNull = false;
                        if (current == 10 || current == 0)
                        {
                            continue;
                        }
                    }

                    // Satir sonu (CR veya LF) -> komutu calistir
                    if (current == 13 || current == 10)
                    {
                        if (current == 13)
                        {
                            skipNextLfOrNull = true;
                        }

                        if (echoEnabled)
                        {
                            SendText(stream, "\r\n");
                        }

                        string command = lineBuffer.ToString().Trim();
                        lineBuffer.Length = 0;

                        if (command.Length > 0)
                        {
                            LogEvent(string.Format("[{0}] TELNET ({1}): {2}", this.ipAddress, clientEndpoint, command));

                            string response;
                            bool keepConnected = ExecuteCommand(command, out response);

                            if (response.Length > 0)
                            {
                                SendText(stream, response + "\r\n");
                            }

                            if (!keepConnected)
                            {
                                try
                                {
                                    if (skipNextLfOrNull && stream.DataAvailable)
                                    {
                                        stream.ReadByte();
                                    }
                                    client.Client.Shutdown(SocketShutdown.Send);
                                }
                                catch
                                {
                                }
                                break;
                            }
                        }

                        SendText(stream, ">");
                        continue;
                    }

                    // Backspace (0x08) veya DEL (0x7F)
                    if (current == 8 || current == 127)
                    {
                        if (lineBuffer.Length > 0)
                        {
                            lineBuffer.Length = lineBuffer.Length - 1;
                            if (echoEnabled)
                            {
                                SendBytes(stream, new byte[] { 8, 32, 8 });
                            }
                        }
                        continue;
                    }

                    // Normal yazdirilabilir karakterler (ASCII 32..126 ve ustu)
                    if (current >= 32)
                    {
                        lineBuffer.Append((char)current);
                        if (echoEnabled)
                        {
                            stream.WriteByte(current);
                            stream.Flush();
                        }
                    }
                }
            }
            catch (IOException)
            {
                // Istemci baglantiyi kapatti
            }
            catch (SocketException)
            {
                // Ag hatasi / baglanti sifirlandi
            }
            catch (ObjectDisposedException)
            {
                // Sunucu kapatildi
            }
            catch (Exception ex)
            {
                if (isRunning)
                {
                    LogEvent(string.Format("TELNET client error ({0}): {1}", clientEndpoint, ex.Message));
                }
            }
            finally
            {
                lock (clientsLock)
                {
                    activeClients.Remove(client);
                }

                try
                {
                    client.Close();
                }
                catch
                {
                }
            }
        }

        // TELNET IAC protokol komutlarini ve ECHO secenek muzakeresini isler
        private bool HandleTelnetCommand(NetworkStream stream, ref bool echoOffered, ref bool echoEnabled)
        {
            int cmdByte = stream.ReadByte();
            if (cmdByte == -1)
            {
                return false;
            }

            byte cmd = (byte)cmdByte;

            // Cift IAC (0xFF 0xFF) veri olarak 0xFF anlamina gelir
            if (cmd == IAC)
            {
                return true;
            }

            // 3 baytlik secenek muzakeresi: IAC + (DO | DONT | WILL | WONT) + OPTION
            if (cmd == DO || cmd == DONT || cmd == WILL || cmd == WONT)
            {
                int optByte = stream.ReadByte();
                if (optByte == -1)
                {
                    return false;
                }

                byte option = (byte)optByte;

                if (cmd == DO)
                {
                    if (option == OPT_ECHO)
                    {
                        // Istemci sunucunun ECHO yapmasini istiyor / onayliyor
                        echoEnabled = true;
                        if (!echoOffered)
                        {
                            echoOffered = true;
                            SendTelnetCommand(stream, WILL, OPT_ECHO);
                        }
                    }
                    else
                    {
                        // ECHO disindaki tum secenekler reddedilir (WONT)
                        SendTelnetCommand(stream, WONT, option);
                    }
                }
                else if (cmd == DONT)
                {
                    if (option == OPT_ECHO)
                    {
                        echoEnabled = false;
                        if (echoOffered)
                        {
                            echoOffered = false;
                            SendTelnetCommand(stream, WONT, OPT_ECHO);
                        }
                    }
                }
                else if (cmd == WILL)
                {
                    // Sunucu, istemcinin teklif ettigi secenekleri reddeder (DONT)
                    SendTelnetCommand(stream, DONT, option);
                }
                // WONT icin yanit gerekmez

                return true;
            }

            // Alt muzakere (IAC SB ... IAC SE) gelirse SE'ye kadar atla
            if (cmd == SB)
            {
                int prev = -1;
                while (true)
                {
                    int next = stream.ReadByte();
                    if (next == -1)
                    {
                        return false;
                    }
                    if (prev == IAC && next == SE)
                    {
                        break;
                    }
                    prev = next;
                }
                return true;
            }

            // Diger 2 baytlik TELNET komutlari (NOP, AYT, GA vb.) yok sayilir
            return true;
        }

        // 3 baytlik TELNET secenek paketi olusturur ve gonderir: [IAC, command, option]
        private static void SendTelnetCommand(NetworkStream stream, byte command, byte option)
        {
            byte[] packet = new byte[3];
            packet[0] = IAC;
            packet[1] = command;
            packet[2] = option;
            SendBytes(stream, packet);
        }

        private static void SendText(NetworkStream stream, string text)
        {
            byte[] data = Encoding.ASCII.GetBytes(text);
            SendBytes(stream, data);
        }

        private static void SendBytes(NetworkStream stream, byte[] data)
        {
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        public static void Main(string[] args)
        {
            TELNETServer server = new TELNETServer(args);
            try
            {
                server.Start();
                server.RunConsoleLoop();
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Socket hatasi: " + ex.Message);
                Console.WriteLine("Not: Port 23 icin terminali Yonetici (Administrator) olarak calistirin.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Hata: " + ex.Message);
            }
            finally
            {
                server.Stop();
            }
        }
    }
}
