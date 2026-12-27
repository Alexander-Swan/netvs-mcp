Imports System.Collections.Generic
Imports System.IO
Imports System.Threading

' FX-VB: VB debugger, navigation and tracepoint fixture. Commands are appended to gate-vb.txt
' (run <n> | exit); lines already in the file at startup are ignored. The gate file must exist before launch:
' without it the program writes start, runs 5 visits, writes exit and ends (non-gated mode for navigation cases). Every batch writes batch-begin and
' batch-end records with the counters to oracle-vb-<pid>.jsonl, and every visit a visit record with its token.
' Without a gate file it runs 5 visits and exits. Count and MethodCalls change only through tracepoint
' expressions ({Bump()} increments MethodCalls), so their deltas show how often an expression ran.
Module Program
    Public Count As Integer
    Public MethodCalls As Integer
    Public Generation As Integer

    Public Function Bump() As Integer
        MethodCalls += 1
        Return MethodCalls
    End Function

    Public Function Main(args As String()) As Integer
        Dim dir = Directory.GetCurrentDirectory()
        Dim oracle = Path.Combine(dir, "oracle-vb-" & Environment.ProcessId & ".jsonl")
        Dim gate = Path.Combine(dir, "gate-vb.txt")
        Dim gated = File.Exists(gate)
        Dim seen = 0
        If gated Then
            Try
                seen = File.ReadAllLines(gate).Length
            Catch ex As IOException
            End Try
        End If
        File.AppendAllText(oracle, "{""kind"":""start"",""pid"":" & Environment.ProcessId & ",""gated"":" & gated.ToString().ToLowerInvariant() &
                           ",""ignoredLines"":" & seen & "}" & vbLf)
        If gated Then
            ' Readiness after the existing gate lines are counted; commands appended before it may be ignored.
            File.AppendAllText(oracle, "{""kind"":""ready"",""pid"":" & Environment.ProcessId & ",""ignoredLines"":" & seen & "}" & vbLf)
        End If
        If Not gated Then
            RunBatch(5, oracle)
            Return WriteExit(oracle)
        End If
        Do
            Dim lines As String()
            Try
                lines = File.ReadAllLines(gate)
            Catch ex As IOException
                Thread.Sleep(50)
                Continue Do
            End Try
            While seen < lines.Length
                Dim cmd = lines(seen).Split(" "c)
                seen += 1
                If cmd(0) = "run" Then
                    RunBatch(CInt(cmd(1)), oracle)
                ElseIf cmd(0) = "exit" Then
                    Return WriteExit(oracle)
                End If
            End While
            Thread.Sleep(50)
        Loop
    End Function

    Sub RunBatch(n As Integer, oracle As String)
        Generation += 1
        WriteCounters("batch-begin", oracle)
        For i = 0 To n - 1
            Dim total = Calculator.Twice(i) ' QA:vbCallLine,vbCallColumn@Twice
            VbVisit(i, oracle)
        Next
        WriteCounters("batch-end", oracle)
    End Sub

    Function WriteExit(oracle As String) As Integer
        WriteCounters("exit", oracle)
        Return 0
    End Function

    Sub WriteCounters(kind As String, oracle As String)
        File.AppendAllText(oracle, "{""kind"":""" & kind & """,""generation"":" & Generation & ",""count"":" & Count &
                           ",""methodCalls"":" & MethodCalls & "}" & vbLf)
    End Sub

    Sub VbVisit(i As Integer, oracle As String)
        Dim name As String = "vb" & i
        Dim token As String = "vb-g" & Generation & "-i" & i
        Dim items As New List(Of Integer) From {i, i + 1, i + 2}
        Dim flag As Boolean = (i Mod 2 = 0)
        Dim whenOff As New DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.FromHours(3))
        File.AppendAllText(oracle, "{""kind"":""visit"",""i"":" & i & ",""token"":""" & token & """}" & vbLf) ' QA:vbLoopLine
    End Sub
End Module
