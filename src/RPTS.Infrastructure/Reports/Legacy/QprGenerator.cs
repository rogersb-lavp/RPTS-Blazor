// ---------------------------------------------------------------------------------------------
// Quarterly Progress Report (QPR) generator.
// Ported unchanged in substance from the MVC app's Controllers/ProjReportAsController.cs
// (Create POST and the OpenXml table builders). Only the web plumbing was removed:
// the project record and the 3901.docx template are passed in, and the .docx bytes are returned.
// ---------------------------------------------------------------------------------------------
#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;
using System.Text;
using Wp = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using ss = DocumentFormat.OpenXml.Spreadsheet;
using OpenXmlPowerTools;
using System.Xml.Linq;
using System.Globalization;
using C2 = DocumentFormat.OpenXml.Drawing.Charts;
using RPTS.Core.Entities;

namespace RPTS.Infrastructure.Reports.Legacy.Qpr
{
    public static class ContentControlExtensions
    {
        public static IEnumerable<OpenXmlElement> ContentControls(
            this OpenXmlPart part)
        {
            return part.RootElement
                .Descendants()
                .Where(e => e is SdtBlock || e is SdtRun || e is SdtCell);
        }
        public static IEnumerable<OpenXmlElement> ContentControls(
            this WordprocessingDocument doc)
        {
            foreach (var cc in doc.MainDocumentPart.ContentControls())
                yield return cc;
        }
    }
    /// <summary>Port of ProjReportAsController (report generation only).</summary>
    internal sealed class QprGenerator
    {
        public string outputfileName;
        public byte[] memStream;
        // projVars contains all of the initial variables with get; set;

        public volatile string dat1;
        #region project Variables {get; set;}
        public string explfortasksbehind { get; set; }
        public string workaccomplished { get; set; }
        public string projectmilestone1 { get; set; }
        public string projectmilestone2 { get; set; }
        public string projectmilestone3 { get; set; }
        public string projectmilestone4 { get; set; }
        public string projectmilestone5 { get; set; }
        public string projectmilestone6 { get; set; }
        public string projectmilestone7 { get; set; }
        public string projectmilestone8 { get; set; }
        public string projectmilestone1b { get; set; }
        public string projectmilestone2b { get; set; }
        public string projectmilestone3b { get; set; }
        public string projectmilestone4b { get; set; }
        public string projectmilestone5b { get; set; }
        public string projectmilestone6b { get; set; }
        public string projectmilestone7b { get; set; }
        public string projectmilestone8b { get; set; }

        public string rptPMDescript1 { get; set; }
        public string rptPMDescript2 { get; set; }
        public string rptPMDescript3 { get; set; }
        public string rptPMDescript4 { get; set; }
        public string rptPMDescript5 { get; set; }
        public string rptPMDescript6 { get; set; }
        public string rptPMDescript7 { get; set; }
        public string rptPMDescript8 { get; set; }

        public string rptPMActualDate1 { get; set; }
        public string rptPMActualDate2 { get; set; }
        public string rptPMActualDate3 { get; set; }
        public string rptPMActualDate4 { get; set; }
        public string rptPMActualDate5 { get; set; }
        public string rptPMActualDate6 { get; set; }
        public string rptPMActualDate7 { get; set; }
        public string rptPMActualDate8 { get; set; }


        public string TaskisLate1 { get; set; }
        public string TaskisLate2 { get; set; }
        public string TaskisLate3 { get; set; }
        public string TaskisLate4 { get; set; }
        public string TaskisLate5 { get; set; }
        public string TaskisLate6 { get; set; }
        public string TaskisLate7 { get; set; }
        public string TaskisLate8 { get; set; }
        public string TaskisLate9 { get; set; }
        public string TaskisLate10 { get; set; }

        public string MilestoneisLate1 { get; set; }
        public string MilestoneisLate2 { get; set; }
        public string MilestoneisLate3 { get; set; }
        public string MilestoneisLate4 { get; set; }
        public string MilestoneisLate5 { get; set; }
        public string MilestoneisLate6 { get; set; }
        public string MilestoneisLate7 { get; set; }
        public string MilestoneisLate8 { get; set; }

        public string rptFiscalYr1 { get; set; }
        public string rptFiscalYr2 { get; set; }
        public string rptFiscalYr3 { get; set; }
        public string rptFiscalYr4 { get; set; }
        public string rptFiscalYr5 { get; set; }
        public string rptFiscalYr6 { get; set; }
        public string rptFiscalYr7 { get; set; }

        public string rptBudgetedAmt1 { get; set; }
        public string rptBudgetedAmt2 { get; set; }
        public string rptBudgetedAmt3 { get; set; }
        public string rptBudgetedAmt4 { get; set; }
        public string rptBudgetedAmt5 { get; set; }
        public string rptBudgetedAmt6 { get; set; }
        public string rptBudgetedAmt7 { get; set; }

        public string rptActualExp1 { get; set; }
        public string rptActualExp2 { get; set; }
        public string rptActualExp3 { get; set; }
        public string rptActualExp4 { get; set; }
        public string rptActualExp5 { get; set; }
        public string rptActualExp6 { get; set; }
        public string rptActualExp7 { get; set; }


        public string rptRemaining1 { get; set; }
        public string rptRemaining2 { get; set; }
        public string rptRemaining3 { get; set; }
        public string rptRemaining4 { get; set; }
        public string rptRemaining5 { get; set; }
        public string rptRemaining6 { get; set; }
        public string rptRemaining7 { get; set; }


        public string status1 { get; set; }
        public string status2 { get; set; }
        public string status3 { get; set; }
        public string status4 { get; set; }
        public string status5 { get; set; }
        public string status6 { get; set; }
        public string status7 { get; set; }
        public string status8 { get; set; }
        public string status9 { get; set; }
        public string status10 { get; set; }

        public string rptTotalBudgeted { get; set; }
        public string rptTotalSpent { get; set; }
        public string rptTotalRemaining { get; set; }

        public Decimal rptRemain1 { get; set; }
        public Decimal rptRemain2 { get; set; }
        public Decimal rptRemain3 { get; set; }
        public Decimal rptRemain4 { get; set; }
        public Decimal rptRemain5 { get; set; }
        public Decimal rptRemain6 { get; set; }
        public Decimal rptRemain7 { get; set; }

        public Decimal rptTotal1 { get; set; }
        public Decimal rptTotal2 { get; set; }
        public Decimal rptTotal3 { get; set; }
        public Decimal rptTotal4 { get; set; }
        public Decimal rptTotal5 { get; set; }
        public Decimal rptTotal6 { get; set; }
        public Decimal rptTotal7 { get; set; }

        public Decimal rptbudgamt1 { get; set; }
        public Decimal rptbudgamt2 { get; set; }
        public Decimal rptbudgamt3 { get; set; }
        public Decimal rptbudgamt4 { get; set; }
        public Decimal rptbudgamt5 { get; set; }
        public Decimal rptbudgamt6 { get; set; }
        public Decimal rptbudgamt7 { get; set; }

        public Decimal rptActexp1 { get; set; }
        public Decimal rptActexp2 { get; set; }
        public Decimal rptActexp3 { get; set; }
        public Decimal rptActexp4 { get; set; }
        public Decimal rptActexp5 { get; set; }
        public Decimal rptActexp6 { get; set; }
        public Decimal rptActexp7 { get; set; }

        public Decimal rptremainTotal1 { get; set; }
        public Decimal rptremainTotal2 { get; set; }
        public Decimal rptremainTotal3 { get; set; }
        public Decimal rptremainTotal4 { get; set; }
        public Decimal rptremainTotal5 { get; set; }
        public Decimal rptremainTotal6 { get; set; }
        public Decimal rptremainTotal7 { get; set; }

        public Decimal billedthisqtr { get; set; }   //new
        public string quarterending { get; set; }  //new

        ////
        public string progress1 { get; set; }
        public string progress2 { get; set; }
        public string progress3 { get; set; }
        public string progress4 { get; set; }
        public string progress5 { get; set; }
        public string progress6 { get; set; }
        public string progress7 { get; set; }
        public string progress8 { get; set; }
        public string progress9 { get; set; }
        public string progress10 { get; set; }

        public string task1 { get; set; }
        public string task2 { get; set; }
        public string task3 { get; set; }
        public string task4 { get; set; }
        public string task5 { get; set; }
        public string task6 { get; set; }
        public string task7 { get; set; }
        public string task8 { get; set; }
        public string task9 { get; set; }
        public string task10 { get; set; }
        public string format { get; set; }

        public string task1startdate { get; set; }
        public string task2startdate { get; set; }
        public string task3startdate { get; set; }
        public string task4startdate { get; set; }
        public string task5startdate { get; set; }
        public string task6startdate { get; set; }
        public string task7startdate { get; set; }
        public string task8startdate { get; set; }
        public string task9startdate { get; set; }
        public string task10startdate { get; set; }

        public string task1actualdate { get; set; }
        public string task2actualdate { get; set; }
        public string task3actualdate { get; set; }
        public string task4actualdate { get; set; }
        public string task5actualdate { get; set; }
        public string task6actualdate { get; set; }
        public string task7actualdate { get; set; }
        public string task8actualdate { get; set; }
        public string task9actualdate { get; set; }
        public string task10actualdate { get; set; }



        public string PM1startdate { get; set; }
        public string PM2startdate { get; set; }
        public string PM3startdate { get; set; }
        public string PM4startdate { get; set; }
        public string PM5startdate { get; set; }
        public string PM6startdate { get; set; }
        public string PM7startdate { get; set; }
        public string PM8startdate { get; set; }
        public string PM9startdate { get; set; }
        public string PM10startdate { get; set; }

        public string PM1actualdate { get; set; }
        public string PM2actualdate { get; set; }
        public string PM3actualdate { get; set; }
        public string PM4actualdate { get; set; }
        public string PM5actualdate { get; set; }
        public string PM6actualdate { get; set; }
        public string PM7actualdate { get; set; }
        public string PM8actualdate { get; set; }
        public string PM9actualdate { get; set; }
        public string PM10actualdate { get; set; }





        //SessionStateAttribute s = new SessionStateAttribute(System.Web.SessionState.SessionStateBehavior.Required);

        public string ProjNumber { get; set; }
        public string ProjName { get; set; }
        public string ProjType { get; set; }
        public string ProjEntity { get; set; }
        public string DateApproved { get; set; }
        public string StartDate { get; set; }
        public string SchEndDate { get; set; }
        public string ActualEndDate { get; set; }
        public string CurrentStatus { get; set; }
        public string NameSACchair { get; set; }
        public string NameSACemail { get; set; }
        public string NamePI { get; set; }
        public string NamePIemail { get; set; }
        public string PBFiscalYr1 { get; set; }
        public string PBBudgetedAmt1 { get; set; }
        public string PBActualExpended1 { get; set; }
        public string PBFiscalYr2 { get; set; }
        public string PBBudgetedAmt2 { get; set; }
        public string PBActualExpended2 { get; set; }
        public string PBFiscalYr3 { get; set; }
        public string PBBudgetedAmt3 { get; set; }
        public string PBActualExpended3 { get; set; }
        public string PBFiscalYr4 { get; set; }
        public string PBBudgetedAmt4 { get; set; }
        public string PBActualExpended4 { get; set; }
        public string PBFiscalYr5 { get; set; }
        public string PBBudgetedAmt5 { get; set; }
        public string PBActualExpended5 { get; set; }
        public string PBFiscalYr6 { get; set; }
        public string PBBudgetedAmt6 { get; set; }
        public string PBActualExpended6 { get; set; }
        public string PBFiscalYr7 { get; set; }
        public string PBBudgetedAmt7 { get; set; }
        public string PBActualExpended7 { get; set; }
        public string PTBTaskName1 { get; set; }
        public string PTBSchedStartDate1 { get; set; }
        public string PTBschedCompleteDate1 { get; set; }
        public string PTBStatus1 { get; set; }
        public string PTBPercentComplete1 { get; set; }
        public string PTBActualCompletedate1 { get; set; }
        public string PTBBehindSchedule1 { get; set; }
        public string PTBComments1 { get; set; }
        public string PTBTaskName2 { get; set; }
        public string PTBSchedStartDate2 { get; set; }
        public string PTBschedCompleteDate2 { get; set; }
        public string PTBStatus2 { get; set; }
        public string PTBPercentComplete2 { get; set; }
        public string PTBActualCompletedate2 { get; set; }
        public string PTBBehindSchedule2 { get; set; }
        public string PTBComments2 { get; set; }
        public string PTBTaskName3 { get; set; }
        public string PTBSchedStartDate3 { get; set; }
        public string PTBschedCompleteDate3 { get; set; }
        public string PTBStatus3 { get; set; }
        public string PTBPercentComplete3 { get; set; }
        public string PTBActualCompletedate3 { get; set; }
        public string PTBBehindSchedule3 { get; set; }
        public string PTBComments3 { get; set; }
        public string PTBTaskName4 { get; set; }
        public string PTBSchedStartDate4 { get; set; }
        public string PTBschedCompleteDate4 { get; set; }
        public string PTBStatus4 { get; set; }
        public string PTBPercentComplete4 { get; set; }
        public string PTBActualCompletedate4 { get; set; }
        public string PTBBehindSchedule4 { get; set; }
        public string PTBComments4 { get; set; }
        public string PTBTaskName5 { get; set; }
        public string PTBSchedStartDate5 { get; set; }
        public string PTBschedCompleteDate5 { get; set; }
        public string PTBStatus5 { get; set; }
        public string PTBPercentComplete5 { get; set; }
        public string PTBActualCompletedate5 { get; set; }
        public string PTBBehindSchedule5 { get; set; }
        public string PTBComments5 { get; set; }
        public string PTBTaskName6 { get; set; }
        public string PTBSchedStartDate6 { get; set; }
        public string PTBschedCompleteDate6 { get; set; }
        public string PTBStatus6 { get; set; }
        public string PTBPercentComplete6 { get; set; }
        public string PTBActualCompletedate6 { get; set; }
        public string PTBBehindSchedule6 { get; set; }
        public string PTBComments6 { get; set; }
        public string PTBTaskName7 { get; set; }
        public string PTBSchedStartDate7 { get; set; }
        public string PTBschedCompleteDate7 { get; set; }
        public string PTBStatus7 { get; set; }
        public string PTBPercentComplete7 { get; set; }
        public string PTBActualCompletedate7 { get; set; }
        public string PTBBehindSchedule7 { get; set; }
        public string PTBComments7 { get; set; }
        public string PTBTaskName8 { get; set; }
        public string PTBSchedStartDate8 { get; set; }
        public string PTBschedCompleteDate8 { get; set; }
        public string PTBStatus8 { get; set; }
        public string PTBPercentComplete8 { get; set; }
        public string PTBActualCompletedate8 { get; set; }
        public string PTBBehindSchedule8 { get; set; }
        public string PTBComments8 { get; set; }
        public string PTBTaskName9 { get; set; }
        public string PTBSchedStartDate9 { get; set; }
        public string PTBschedCompleteDate9 { get; set; }
        public string PTBStatus9 { get; set; }
        public string PTBPercentComplete9 { get; set; }
        public string PTBActualCompletedate9 { get; set; }
        public string PTBBehindSchedule9 { get; set; }
        public string PTBComments9 { get; set; }
        public string PTBTaskName10 { get; set; }
        public string PTBSchedStartDate10 { get; set; }
        public string PTBschedCompleteDate10 { get; set; }
        public string PTBStatus10 { get; set; }
        public string PTBPercentComplete10 { get; set; }
        public string PTBActualCompletedate10 { get; set; }
        public string PTBBehindSchedule10 { get; set; }
        public string PTBComments10 { get; set; }
        public string PMDescription1 { get; set; }
        public string PMScheduledDate1 { get; set; }
        public string PMActualDate1 { get; set; }
        public string PMCompleted1 { get; set; }
        public string PMComments1 { get; set; }
        public string PMDescription2 { get; set; }
        public string PMScheduledDate2 { get; set; }
        public string PMActualDate2 { get; set; }
        public string PMCompleted2 { get; set; }
        public string PMComments2 { get; set; }
        public string PMDescription3 { get; set; }
        public string PMScheduledDate3 { get; set; }
        public string PMActualDate3 { get; set; }
        public string PMCompleted3 { get; set; }
        public string PMComments3 { get; set; }
        public string PMDescription4 { get; set; }
        public string PMScheduledDate4 { get; set; }
        public string PMActualDate4 { get; set; }
        public string PMCompleted4 { get; set; }
        public string PMComments4 { get; set; }
        public string PMDescription5 { get; set; }
        public string PMScheduledDate5 { get; set; }
        public string PMActualDate5 { get; set; }
        public string PMCompleted5 { get; set; }
        public string PMComments5 { get; set; }
        public string PMDescription6 { get; set; }
        public string PMScheduledDate6 { get; set; }
        public string PMActualDate6 { get; set; }
        public string PMCompleted6 { get; set; }
        public string PMComments6 { get; set; }
        public string PMDescription7 { get; set; }
        public string PMScheduledDate7 { get; set; }
        public string PMActualDate7 { get; set; }
        public string PMCompleted7 { get; set; }
        public string PMComments7 { get; set; }
        public string PMDescription8 { get; set; }
        public string PMScheduledDate8 { get; set; }
        public string PMActualDate8 { get; set; }
        public string PMCompleted8 { get; set; }
        public string PMComments8 { get; set; }
        public string PDDeliverableNumber1 { get; set; }
        public string PDDescription1 { get; set; }
        public string PDScheduledDate1 { get; set; }
        public string PDActualDate1 { get; set; }
        public string PDReportNumberiA1 { get; set; }
        public string PDRCompleted1 { get; set; }
        public string PDComments1 { get; set; }
        public string PDDeliverableNumber2 { get; set; }
        public string PDDescription2 { get; set; }
        public string PDScheduledDate2 { get; set; }
        public string PDActualDate2 { get; set; }
        public string PDReportNumberiA2 { get; set; }
        public string PDRCompleted2 { get; set; }
        public string PDComments2 { get; set; }
        public string PDDeliverableNumber3 { get; set; }
        public string PDDescription3 { get; set; }
        public string PDScheduledDate3 { get; set; }
        public string PDActualDate3 { get; set; }
        public string PDReportNumberiA3 { get; set; }
        public string PDRCompleted3 { get; set; }
        public string PDComments3 { get; set; }
        public string PDDeliverableNumber4 { get; set; }
        public string PDDescription4 { get; set; }
        public string PDScheduledDate4 { get; set; }
        public string PDActualDate4 { get; set; }
        public string PDReportNumberiA4 { get; set; }
        public string PDRCompleted4 { get; set; }
        public string PDComments4 { get; set; }
        public string PDDeliverableNumber5 { get; set; }
        public string PDDescription5 { get; set; }
        public string PDScheduledDate5 { get; set; }
        public string PDActualDate5 { get; set; }
        public string PDReportNumberiA5 { get; set; }
        public string PDRCompleted5 { get; set; }
        public string PDComments5 { get; set; }
        public string PDDeliverableNumber6 { get; set; }
        public string PDDescription6 { get; set; }
        public string PDScheduledDate6 { get; set; }
        public string PDActualDate6 { get; set; }
        public string PDReportNumberiA6 { get; set; }
        public string PDRCompleted6 { get; set; }
        public string PDComments6 { get; set; }
        public string PDDeliverableNumber7 { get; set; }
        public string PDDescription7 { get; set; }
        public string PDScheduledDate7 { get; set; }
        public string PDActualDate7 { get; set; }
        public string PDReportNumberiA7 { get; set; }
        public string PDRCompleted7 { get; set; }
        public string PDComments7 { get; set; }
        public string PDDeliverableNumber8 { get; set; }
        public string PDDescription8 { get; set; }
        public string PDScheduledDate8 { get; set; }
        public string PDActualDate8 { get; set; }
        public string PDReportNumberiA8 { get; set; }
        public string PDRCompleted8 { get; set; }
        public string PDComments8 { get; set; }
        public string RWPRevisionDate1 { get; set; }
        public string RWPDescription1 { get; set; }
        public string RWPFundsAdded1 { get; set; }
        public string RWPTimeExtension1 { get; set; }
        public string RWPRevisionDate2 { get; set; }
        public string RWPDescription2 { get; set; }
        public string RWPFundsAdded2 { get; set; }
        public string RWPTimeExtension2 { get; set; }
        public string RWPRevisionDate3 { get; set; }
        public string RWPDescription3 { get; set; }
        public string RWPFundsAdded3 { get; set; }
        public string RWPTimeExtension3 { get; set; }
        public string RWPRevisionDate4 { get; set; }
        public string RWPDescription4 { get; set; }
        public string RWPFundsAdded4 { get; set; }
        public string RWPTimeExtension4 { get; set; }
        public string RWPRevisionDate5 { get; set; }
        public string RWPDescription5 { get; set; }
        public string RWPFundsAdded5 { get; set; }
        public string RWPTimeExtension5 { get; set; }
        public string RWPRevisionDate6 { get; set; }
        public string RWPDescription6 { get; set; }
        public string RWPFundsAdded6 { get; set; }
        public string RWPTimeExtension6 { get; set; }
        public string RWPRevisionDate7 { get; set; }
        public string RWPDescription7 { get; set; }
        public string RWPFundsAdded7 { get; set; }
        public string RWPTimeExtension7 { get; set; }
        public string OPCDate1 { get; set; }
        public string OPCCommentUpdate1 { get; set; }
        public string OPCDate2 { get; set; }
        public string OPCCommentUpdate2 { get; set; }
        public string OPCDate3 { get; set; }
        public string OPCCommentUpdate3 { get; set; }
        public string OPCDate4 { get; set; }
        public string OPCCommentUpdate4 { get; set; }
        public string OPCDate5 { get; set; }
        public string OPCCommentUpdate5 { get; set; }
        public string OPCDate6 { get; set; }
        public string OPCCommentUpdate6 { get; set; }
        public string OPCDate7 { get; set; }
        public string OPCCommentUpdate7 { get; set; }
        public string OPCDate8 { get; set; }
        public string OPCCommentUpdate8 { get; set; }
        public string OPCDate9 { get; set; }
        public string OPCCommentUpdate9 { get; set; }
        public string OPCDate10 { get; set; }
        public string OPCCommentUpdate10 { get; set; }
        public string OPCDate11 { get; set; }
        public string OPCCommentUpdate11 { get; set; }
        public string OPCDate12 { get; set; }
        public string OPCCommentUpdate12 { get; set; }
        public string ImplementationAssessmentApproval { get; set; }
        public string ImplementationPlanApproval { get; set; }
        public string ImplementationStatus { get; set; }
        public string IRDateofImplement1 { get; set; }
        public string IRDescriptionofImpl1 { get; set; }
        public string IRCostofImplement1 { get; set; }
        public string IRValueofImplement1 { get; set; }
        public string IRDateofImplement2 { get; set; }
        public string IRDescriptionofImpl2 { get; set; }
        public string IRCostofImplement2 { get; set; }
        public string IRValueofImplement2 { get; set; }
        public string IRDateofImplement3 { get; set; }
        public string IRDescriptionofImpl3 { get; set; }
        public string IRCostofImplement3 { get; set; }
        public string IRValueofImplement3 { get; set; }
        public string IRDateofImplement4 { get; set; }
        public string IRDescriptionofImpl4 { get; set; }
        public string IRCostofImplement4 { get; set; }
        public string IRValueofImplement4 { get; set; }
        public string IRDateofImplement5 { get; set; }
        public string IRDescriptionofImpl5 { get; set; }
        public string IRCostofImplement5 { get; set; }
        public string IRValueofImplement5 { get; set; }
        public string IRDateofImplement6 { get; set; }
        public string IRDescriptionofImpl6 { get; set; }
        public string IRCostofImplement6 { get; set; }
        public string IRValueofImplement6 { get; set; }
        public string DateLastCh { get; set; }

        public bool Shading1 { get; set; }
        public bool Shading2 { get; set; }
        public bool Shading3 { get; set; }
        public bool Shading4 { get; set; }
        public bool Shading5 { get; set; }
        public bool Shading6 { get; set; }
        public bool Shading7 { get; set; }

        #endregion
        //
        public static string ReNonAlpha(string text)
        {
            StringBuilder sb = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')
                    sb.Append(text[i]);
            }

            return sb.ToString();
        }

        static int[] newData = { 50, 40, 30 };

        public static void CopyStream(Stream input, Stream output)
        {
            byte[] buffer = new byte[32768];
            while (true)
            {
                int read = input.Read(buffer, 0, buffer.Length);
                if (read <= 0)
                    return;
                output.Write(buffer, 0, read);
            }
        }
        /// <summary>
        /// /////////////////////////////////////////////////////
        /// addition of the new chart method for the word doc
        /// </summary>
        /// <param name="reportA"></param>
        /// <returns></returns>
        ///
        public class ChartData
        {
            public string[] SeriesNames;
            public string[] CategoryNames;
            public double[][] Values;
        }

        #region Declarations
        public static class A
        {
            public static XNamespace a =
                "http://schemas.openxmlformats.org/drawingml/2006/main";

            public static XName schemeClr = a + "schemeClr";

        }

        public static class C
        {
            public static XNamespace c =
                "http://schemas.openxmlformats.org/drawingml/2006/chart";

            public static XName cat = c + "cat";

            public static XName externalData = c + "externalData";

            public static XName formatCode = c + "formatCode";

            public static XName idx = c + "idx";

            public static XName numCache = c + "numCache";
            public static XName numFmt = c + "numFmt";
            public static XName numLit = c + "numLit";
            public static XName numRef = c + "numRef";

            public static XName order = c + "order";

            public static XName pt = c + "pt";
            public static XName ptCount = c + "ptCount";

            public static XName ser = c + "ser";

            public static XName spPr = c + "spPr";

            public static XName strCache = c + "strCache";
            public static XName strLit = c + "strLit";
            public static XName strRef = c + "strRef";

            public static XName tx = c + "tx";

            public static XName v = c + "v";
            public static XName val = c + "val";

        }


        public static class MC
        {
            public static XNamespace mc =
                "http://schemas.openxmlformats.org/markup-compatibility/2006";
            public static XName AlternateContent = mc + "AlternateContent";
            public static XName Choice = mc + "Choice";
            public static XName Fallback = mc + "Fallback";
            public static XName Ignorable = mc + "Ignorable";
            public static XName PreserveAttributes = mc + "PreserveAttributes";
        }



        public static class W
        {
            public static XNamespace w =
                "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            //public static XName abstractNum = w + "abstractNum";
            //public static XName abstractNumId = w + "abstractNumId";
            public static XName accent1 = w + "accent1";
            public static XName accent2 = w + "accent2";

            public static XName body = w + "body";

            public static XName br = w + "br";

            public static XName cr = w + "cr";

            public static XName dayLong = w + "dayLong";
            public static XName dayShort = w + "dayShort";

            public static XName drawing = w + "drawing";

            public static XName endnote = w + "endnote";

            public static XName footnote = w + "footnote";

            public static XName ftr = w + "ftr";

            public static XName hdr = w + "hdr";

            public static XName monthLong = w + "monthLong";
            public static XName monthShort = w + "monthShort";

            public static XName noBreakHyphen = w + "noBreakHyphen";

            public static XName pgNum = w + "pgNum";

            public static XName pict = w + "pict";

            public static XName ptab = w + "ptab";

            public static XName sdt = w + "sdt";
            public static XName sdtContent = w + "sdtContent";
            public static XName sdtEndPr = w + "sdtEndPr";
            public static XName sdtPr = w + "sdtPr";

            public static XName softHyphen = w + "softHyphen";

            public static XName sym = w + "sym";

            public static XName t = w + "t";

            public static XName tab = w + "tab";

            public static XName tag = w + "tag";

            public static XName tc = w + "tc";

            public static XName txbxContent = w + "txbxContent";

            public static XName val = w + "val";

            public static XName yearLong = w + "yearLong";
            public static XName yearShort = w + "yearShort";

            public static XName[] BlockLevelContentContainers =
            {
            W.body,
            W.tc,
            W.txbxContent,
            W.hdr,
            W.ftr,
            W.endnote,
            W.footnote
        };

            public static XName[] SubRunLevelContent =
            {
            W.br,
            W.cr,
            W.dayLong,
            W.dayShort,
            W.drawing,
            W.drawing,
            W.monthLong,
            W.monthShort,
            W.noBreakHyphen,
            W.ptab,
            W.pgNum,
            W.pict,
            W.softHyphen,
            W.sym,
            W.t,
            W.tab,
            W.yearLong,
            W.yearShort,
            MC.AlternateContent,
        };
        }



        public class InvalidOpenXmlDocumentException : Exception
        {
            public InvalidOpenXmlDocumentException(string message) : base(message) { }
        }

        public class OpenXmlPowerToolsException : Exception
        {
            public OpenXmlPowerToolsException(string message) : base(message) { }
        }

        public class ColumnReferenceOutOfRange : Exception
        {
            public ColumnReferenceOutOfRange(string columnReference)
                : base(string.Format("Column reference ({0}) is out of range.", columnReference))
            {
            }
        }

        public class WorksheetAlreadyExistsException : Exception
        {
            public WorksheetAlreadyExistsException(string sheetName)
                : base(string.Format("The worksheet ({0}) already exists.", sheetName))
            {
            }
        }

        #endregion



        public void ChangeChartPart(ChartPart chartPart1, int maxAxis)
        {
            int maxAxVal = maxAxis;

            C2.ChartSpace chartSpace1 = chartPart1.ChartSpace;

            C2.Chart chart1 = chartSpace1.GetFirstChild<C2.Chart>();

            C2.PlotArea plotArea1 = chart1.GetFirstChild<C2.PlotArea>();

            C2.ValueAxis valueAxis1 = plotArea1.GetFirstChild<C2.ValueAxis>();

            C2.Scaling scaling1 = valueAxis1.GetFirstChild<C2.Scaling>();
            C2.MinAxisValue minAxisValue1;

            minAxisValue1 = scaling1.GetFirstChild<C2.MinAxisValue>();

            scaling1.RemoveChild<C2.MinAxisValue>(minAxisValue1);
            minAxisValue1 = new C2.MinAxisValue() { Val = 0 };

            if (maxAxis != 0)
            {
                C2.MaxAxisValue maxAxisValue1 = new C2.MaxAxisValue() { Val = maxAxis };
                scaling1.Append(maxAxisValue1);
            }

            scaling1.Append(minAxisValue1);

            //****************************************************************************
            //   MODIFYING THE CHANGECHARTPART METHOD TO NOT FORCE THE VALUE TO % AS IT
            //   DOES NOT ALWAYS WORK IN DIFFERENT VERSIONS OF WORD
            //
            //C2.CategoryAxis catAx1 = plotArea1.GetFirstChild<C2.CategoryAxis>();
            //C2.NumberingFormat numFmt1 = catAx1.GetFirstChild<C2.NumberingFormat>();

            //// catAx1.RemoveChild<C2.NumberingFormat>(numFmt1);

            //numFmt1 = new C2.NumberingFormat() { FormatCode = "0%" };
            ////   catAx1.Append(numFmt1);

            //C2.BarChart barchart1 = plotArea1.GetFirstChild<C2.BarChart>();
            //C2.BarChartSeries cser = barchart1.GetFirstChild<C2.BarChartSeries>();
            //C2.DataLabels datalbl1 = cser.GetFirstChild<C2.DataLabels>();
            //C2.NumberingFormat nbrfmt2 = datalbl1.GetFirstChild<C2.NumberingFormat>();
            //nbrfmt2 = new C2.NumberingFormat() { FormatCode = "0%" };
            //  datalbl1.AppendChild(nbrfmt2);

            //  firstSeries.Parent.Elements(C.ser).Skip(1).Remove();

            //  C2.DataLabels datalbl2 = cser.GetFirstChild<C2.DataLabels>.Skip(1); // GetFirstChild<C2.DataLabels>.Skip(1); //      Skip<1>.GetFirstChild<C2.DataLabels>();



            //  datalbl1.Append(nbrfmt2);




        }


        private static void UpdateChart(ChartPart chartPart, ChartData chartData)
        {
            if (chartData.Values.Length != chartData.SeriesNames.Length)
                throw new ArgumentException("Invalid chart data");
            foreach (var ser in chartData.Values)
            {
                if (ser.Length != chartData.CategoryNames.Length)
                    throw new ArgumentException("Invalid chart data");
            }

            UnlinkSpreadsheet(chartPart);
            UpdateSeries(chartPart, chartData);
        }

        private static void UpdateSeries(ChartPart chartPart, ChartData chartData)
        {
            XDocument cpXDoc = chartPart.GetXDocument();
            XElement root = cpXDoc.Root;
            var firstSeries = root.Descendants(C.ser).FirstOrDefault();
            var numLit = firstSeries.Elements(C.val).Elements(C.numLit).FirstOrDefault();
            //  var maxAxisV = root.Descendants()

            // C2.MaxAxisValue maxAxisValue1 = new C2.MaxAxisValue() { Val = 1.0001D };
            // remove all but first series
            firstSeries.Parent.Elements(C.ser).Skip(1).Remove();

            var newSetOfSeries = chartData.SeriesNames
                .Select((string sn, int si) =>
                {
                    XElement cat = null;

                    if (firstSeries.Elements(C.cat).Elements(C.numLit).Any())
                    {
                        cat = new XElement(C.cat,
                            new XElement(C.numLit,
                                firstSeries.Elements(C.cat).Elements(C.numLit).Elements(C.formatCode),
                                new XElement(C.ptCount, new XAttribute("val", chartData.CategoryNames.Length)),
                                chartData.CategoryNames.Select((string cn, int ci) =>
                                {
                                    var newPt = new XElement(C.pt,
                                        new XAttribute("idx", ci),
                                        new XElement(C.v,
                                            Int32.Parse(chartData.CategoryNames[ci]).ToString()));  // convert to int and back to string
                                                                                                    // to make sure that the cat names are integer values, i.e. dates
                                    return newPt;
                                })));
                    }
                    else
                    {
                        cat = new XElement(C.cat,
                            new XElement(C.strLit,
                                new XElement(C.ptCount, new XAttribute("val", chartData.CategoryNames.Length)),
                                chartData.CategoryNames.Select((string cn, int ci) =>
                                {
                                    var newPt = new XElement(C.pt,
                                        new XAttribute("idx", ci),
                                        new XElement(C.v, chartData.CategoryNames[ci]));
                                    return newPt;
                                })));
                    }

                    var newSer = new XElement(C.ser,
                        new XElement(C.idx, new XAttribute("val", si)),
                        new XElement(C.order, new XAttribute("val", si)),
                        new XElement(C.tx,
                            new XElement(C.v, sn)),
                        firstSeries.Elements().Where(e => e.Name == C.spPr),
                        cat,
                        new XElement(C.val,
                            new XElement(C.numLit,
                                numLit.Elements(C.formatCode),
                                new XElement(C.ptCount, new XAttribute("val", chartData.CategoryNames.Length)),
                                chartData.CategoryNames.Select((string cn, int ci) =>
                                {
                                    var newPt = new XElement(C.pt,
                                        new XAttribute("idx", ci),
                                        new XElement(C.v, chartData.Values[si][ci]));
                                    return newPt;
                                }))),
                        firstSeries.Elements().Where(e => e.Name != C.idx &&
                            e.Name != C.order &&
                            e.Name != C.tx &&
                            e.Name != C.cat &&
                            e.Name != C.val &&
                            e.Name != C.spPr)
                    );
                    int accentNumber = (si % 6) + 1;
                    newSer = (XElement)UpdateAccentTransform(newSer, accentNumber);
                    return newSer;
                });
            firstSeries.ReplaceWith(newSetOfSeries);
            chartPart.PutXDocument();
        }
        private static object UpdateAccentTransform(XNode node, int accentNumber)
        {
            XElement element = node as XElement;
            if (element != null)
            {
                if (element.Name == A.schemeClr && (string)element.Attribute("val") == "accent1")
                    return new XElement(A.schemeClr, new XAttribute("val", "accent" + accentNumber));

                return new XElement(element.Name,
                    element.Attributes(),
                    element.Nodes().Select(n => UpdateAccentTransform(n, accentNumber)));
            }
            return node;
        }
        private static void UnlinkSpreadsheet(ChartPart chartPart)
        {
            XDocument cpx = chartPart.GetXDocument();
            XElement newRoot = (XElement)UnlinkSpreadsheetTransform(cpx.Root);
            cpx.Root.ReplaceWith(newRoot);
            chartPart.PutXDocument();
            var workbookPartPair = chartPart.Parts.FirstOrDefault(p => p.OpenXmlPart.ContentType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            if (workbookPartPair != null)
                chartPart.DeletePart(workbookPartPair.OpenXmlPart);
        }

        private static object UnlinkSpreadsheetTransform(XNode node)
        {
            XElement element = node as XElement;
            if (element != null)
            {
                if (element.Name == C.externalData)
                    return null;

                if (element.Name == C.numFmt)
                    return new XElement(element.Name,
                        element.Attribute("formatCode"));

                if (element.Name == C.numRef)
                    return new XElement(C.numLit,
                        element.Elements(C.numCache).Elements());

                if (element.Name == C.strRef)
                    return new XElement(C.strLit,
                        element.Elements(C.strCache).Elements());

                if (element.Name == C.tx && element.Parent.Name == C.ser)
                    return new XElement(C.tx, element.Descendants(C.v));

                return new XElement(element.Name,
                    element.Attributes(),
                    element.Nodes().Select(n => UnlinkSpreadsheetTransform(n)));
            }
            return node;
        }

        /// <summary>Builds the QPR .docx for <paramref name="source"/> from the 3901.docx template bytes.</summary>
        public byte[] Generate(ProjReport source, byte[] template)
        {
            //************************************************************************
            //  Main Create() method  Aug 2015 BR
            //  This is the main routine to generate the OpenXmlDocument
            //  and manipulate all of the variables.  There are 2 active databases
            //  dbo.ProjReports (main data) and dbo.ProjReportAs (extra fill in data)
            //************************************************************************


            ProjReport report = source;
            ProjReportAs reportA = new ProjReportAs { ID = source.ID };

            DocumentFormat.OpenXml.Wordprocessing.Text textContent;
            string fileName = "C:\\Users\\baro236\\Desktop\\3901.docx";
            string projectType = " ";
            DateTime dateValue;
                #region set report.Project variables != null else =0 or =" "
            if (report.ProjNumber != null) { ProjNumber = report.ProjNumber; } else ProjNumber = " ";
            if (report.ProjName != null) { ProjName = report.ProjName; } else ProjName = " ";
            if (report.ProjType != null) { ProjType = report.ProjType; } else ProjType = " ";
            if (report.ProjEntity != null) { ProjEntity = report.ProjEntity; } else ProjEntity = " ";
            if (report.DateApproved != null && report.DateApproved.Length > 6) { DateApproved = report.DateApproved; } else DateApproved = "";
            if (report.QtrEnding != null && report.QtrEnding.Length > 6) { quarterending = report.QtrEnding; } else quarterending = "";
            //  Add test for QTR End Date, send error to View if date missing
          
            if (DateTime.TryParse(quarterending, out dateValue))
            {
                /* message removed */;
               
            }
            else
            {
                /* message removed */;
            }


            if (report.ExplforTasksBehindSch != null) { explfortasksbehind = report.ExplforTasksBehindSch; } else { explfortasksbehind = " "; }
            if (report.WorkAccomplishedandProblsEnc != null) { workaccomplished = report.WorkAccomplishedandProblsEnc; } else { workaccomplished = " "; }

            if (report.StartDate != null && report.StartDate.Length > 6) { StartDate = report.StartDate; } else StartDate = " ";
            if (report.SchEndDate != null) { SchEndDate = report.SchEndDate; } else SchEndDate = " ";
            if (report.ActualEndDate != null) { ActualEndDate = report.ActualEndDate; } else ActualEndDate = " ";
            if (report.CurrentStatus != null) { CurrentStatus = report.CurrentStatus; } else CurrentStatus = " ";
            if (report.NameSACchair != null) { NameSACchair = report.NameSACchair; } else NameSACchair = " ";
            if (report.NameSACemail != null) { NameSACemail = report.NameSACemail; } else NameSACemail = " ";
            if (report.NamePI != null) { NamePI = report.NamePI; } else NamePI = " ";
            if (report.NamePIemail != null) { NamePIemail = report.NamePIemail; } else NamePIemail = " ";
            if (report.PBFiscalYr1 != null) { PBFiscalYr1 = report.PBFiscalYr1; } else PBFiscalYr1 = " ";
            if (report.PBBudgetedAmt1 != null) { rptBudgetedAmt1 = report.PBBudgetedAmt1; } else rptBudgetedAmt1 = "0";
            if (report.PBActualExpended1 != null) { rptActualExp1 = report.PBActualExpended1; } else rptActualExp1 = "0";
            if (report.PBFiscalYr2 != null) { PBFiscalYr2 = report.PBFiscalYr2; } else PBFiscalYr2 = "0";
            if (report.PBBudgetedAmt2 != null) { rptBudgetedAmt2 = report.PBBudgetedAmt2; } else rptBudgetedAmt2 = "0";
            if (report.PBActualExpended2 != null) { rptActualExp2 = report.PBActualExpended2; } else rptActualExp2 = "0";
            if (report.PBFiscalYr3 != null) { PBFiscalYr3 = report.PBFiscalYr3; } else PBFiscalYr3 = "0";
            if (report.PBBudgetedAmt3 != null) { rptBudgetedAmt3 = report.PBBudgetedAmt3; } else rptBudgetedAmt3 = "0";
            if (report.PBActualExpended3 != null) { rptActualExp3 = report.PBActualExpended3; } else rptActualExp3 = "0";
            if (report.PBFiscalYr4 != null) { PBFiscalYr4 = report.PBFiscalYr4; } else PBFiscalYr4 = "0";
            if (report.PBBudgetedAmt4 != null) { rptBudgetedAmt4 = report.PBBudgetedAmt4; } else rptBudgetedAmt4 = "0";
            if (report.PBActualExpended4 != null) { rptActualExp4 = report.PBActualExpended4; } else rptActualExp4 = "0";
            if (report.PBFiscalYr5 != null) { PBFiscalYr5 = report.PBFiscalYr5; } else PBFiscalYr5 = "0";
            if (report.PBBudgetedAmt5 != null) { rptBudgetedAmt5 = report.PBBudgetedAmt5; } else rptBudgetedAmt5 = "0";
            if (report.PBActualExpended5 != null) { rptActualExp5 = report.PBActualExpended5; } else rptActualExp5 = "0";
            if (report.PBFiscalYr6 != null) { PBFiscalYr6 = report.PBFiscalYr6; } else PBFiscalYr6 = "0";
            if (report.PBBudgetedAmt6 != null) { rptBudgetedAmt6 = report.PBBudgetedAmt6; } else rptBudgetedAmt6 = "0";
            if (report.PBActualExpended6 != null) { rptActualExp6 = report.PBActualExpended6; } else rptActualExp6 = "0";
            if (report.PBFiscalYr7 != null) { PBFiscalYr7 = report.PBFiscalYr7; } else PBFiscalYr7 = "0";
            if (report.PBBudgetedAmt7 != null) { rptBudgetedAmt7 = report.PBBudgetedAmt7; } else rptBudgetedAmt7 = "0";
            if (report.PBActualExpended7 != null) { rptActualExp7 = report.PBActualExpended7; } else rptActualExp7 = "0";
            if (report.PTBTaskName1 != null) { PTBTaskName1 = report.PTBTaskName1; } else PTBTaskName1 = " ";
            if (report.PTBSchedStartDate1 != null) { PTBSchedStartDate1 = report.PTBSchedStartDate1; } else PTBSchedStartDate1 = "-";
            if (report.PTBschedCompleteDate1 != null) { PTBschedCompleteDate1 = report.PTBschedCompleteDate1; } else PTBschedCompleteDate1 = "-";
            if (report.PTBStatus1 != null) { PTBStatus1 = report.PTBStatus1; } else PTBStatus1 = " ";
            if (report.PTBComments1 != null) { PTBComments1 = report.PTBComments1; } else PTBComments1 = " ";
            if (report.PTBPercentComplete1 != null) { PTBPercentComplete1 = report.PTBPercentComplete1; } else PTBPercentComplete1 = " ";
            if (report.PTBActualCompletedate1 != null) { PTBActualCompletedate1 = report.PTBActualCompletedate1; } else PTBActualCompletedate1 = "-";
            if (report.PTBBehindSchedule1 != null) { PTBBehindSchedule1 = report.PTBBehindSchedule1; } else PTBBehindSchedule1 = " ";
            if (report.PTBTaskName2 != null) { PTBTaskName2 = report.PTBTaskName2; } else PTBTaskName2 = " ";
            if (report.PTBSchedStartDate2 != null) { PTBSchedStartDate2 = report.PTBSchedStartDate2; } else PTBSchedStartDate2 = "-";
            if (report.PTBschedCompleteDate2 != null) { PTBschedCompleteDate2 = report.PTBschedCompleteDate2; } else PTBschedCompleteDate2 = "-";
            if (report.PTBStatus2 != null) { PTBStatus2 = report.PTBStatus2; } else PTBStatus2 = " ";
            if (report.PTBPercentComplete2 != null) { PTBPercentComplete2 = report.PTBPercentComplete2; } else PTBPercentComplete2 = " ";
            if (report.PTBActualCompletedate2 != null) { PTBActualCompletedate2 = report.PTBActualCompletedate2; } else PTBActualCompletedate2 = "-";
            if (report.PTBBehindSchedule2 != null) { PTBBehindSchedule2 = report.PTBBehindSchedule2; } else PTBBehindSchedule2 = " ";
            if (report.PTBComments2 != null) { PTBComments2 = report.PTBComments2; } else PTBComments2 = " ";
            if (report.PTBTaskName3 != null) { PTBTaskName3 = report.PTBTaskName3; } else PTBTaskName3 = " ";
            if (report.PTBSchedStartDate3 != null) { PTBSchedStartDate3 = report.PTBSchedStartDate3; } else PTBSchedStartDate3 = "-";
            if (report.PTBschedCompleteDate3 != null) { PTBschedCompleteDate3 = report.PTBschedCompleteDate3; } else PTBschedCompleteDate3 = "-";
            if (report.PTBStatus3 != null) { PTBStatus3 = report.PTBStatus3; } else PTBStatus3 = " ";
            if (report.PTBPercentComplete3 != null) { PTBPercentComplete3 = report.PTBPercentComplete3; } else PTBPercentComplete3 = " ";
            if (report.PTBActualCompletedate3 != null) { PTBActualCompletedate3 = report.PTBActualCompletedate3; } else PTBActualCompletedate3 = "-";
            if (report.PTBBehindSchedule3 != null) { PTBBehindSchedule3 = report.PTBBehindSchedule3; } else PTBBehindSchedule3 = " ";
            if (report.PTBComments3 != null) { PTBComments3 = report.PTBComments3; } else PTBComments3 = " ";

            if (report.PTBTaskName4 != null) { PTBTaskName4 = report.PTBTaskName4; } else PTBTaskName4 = " ";
            if (report.PTBSchedStartDate4 != null) { PTBSchedStartDate4 = report.PTBSchedStartDate4; } else PTBSchedStartDate4 = "-";
            if (report.PTBschedCompleteDate4 != null) { PTBschedCompleteDate4 = report.PTBschedCompleteDate4; } else PTBschedCompleteDate4 = "-";
            if (report.PTBStatus4 != null) { PTBStatus4 = report.PTBStatus4; } else PTBStatus4 = " ";
            if (report.PTBPercentComplete4 != null) { PTBPercentComplete4 = report.PTBPercentComplete4; } else PTBPercentComplete4 = " ";
            if (report.PTBActualCompletedate4 != null) { PTBActualCompletedate4 = report.PTBActualCompletedate4; } else PTBActualCompletedate4 = "-";
            if (report.PTBBehindSchedule4 != null) { PTBBehindSchedule4 = report.PTBBehindSchedule4; } else PTBBehindSchedule4 = " ";
            if (report.PTBComments4 != null) { PTBComments4 = report.PTBComments4; } else PTBComments4 = " ";
            if (report.PTBTaskName5 != null) { PTBTaskName5 = report.PTBTaskName5; } else PTBTaskName5 = " ";
            if (report.PTBSchedStartDate5 != null) { PTBSchedStartDate5 = report.PTBSchedStartDate5; } else PTBSchedStartDate5 = "-";
            if (report.PTBschedCompleteDate5 != null) { PTBschedCompleteDate5 = report.PTBschedCompleteDate5; } else PTBschedCompleteDate5 = "-";
            if (report.PTBStatus5 != null) { PTBStatus5 = report.PTBStatus5; } else PTBStatus5 = " ";
            if (report.PTBPercentComplete5 != null) { PTBPercentComplete5 = report.PTBPercentComplete5; } else PTBPercentComplete5 = " ";
            if (report.PTBActualCompletedate5 != null) { PTBActualCompletedate5 = report.PTBActualCompletedate5; } else PTBActualCompletedate5 = "-";
            if (report.PTBBehindSchedule5 != null) { PTBBehindSchedule5 = report.PTBBehindSchedule5; } else PTBBehindSchedule5 = " ";
            if (report.PTBComments5 != null) { PTBComments5 = report.PTBComments5; } else PTBComments5 = " ";
            if (report.PTBTaskName6 != null) { PTBTaskName6 = report.PTBTaskName6; } else PTBTaskName6 = " ";
            if (report.PTBSchedStartDate6 != null) { PTBSchedStartDate6 = report.PTBSchedStartDate6; } else PTBSchedStartDate6 = "-";
            if (report.PTBschedCompleteDate6 != null) { PTBschedCompleteDate6 = report.PTBschedCompleteDate6; } else PTBschedCompleteDate6 = "-";
            if (report.PTBStatus6 != null) { PTBStatus6 = report.PTBStatus6; } else PTBStatus6 = " ";
            if (report.PTBPercentComplete6 != null) { PTBPercentComplete6 = report.PTBPercentComplete6; } else PTBPercentComplete6 = " ";
            if (report.PTBActualCompletedate6 != null) { PTBActualCompletedate6 = report.PTBActualCompletedate6; } else PTBActualCompletedate6 = "-";
            if (report.PTBBehindSchedule6 != null) { PTBBehindSchedule6 = report.PTBBehindSchedule6; } else PTBBehindSchedule6 = " ";
            if (report.PTBComments6 != null) { PTBComments6 = report.PTBComments6; } else PTBComments6 = " ";
            if (report.PTBTaskName7 != null) { PTBTaskName7 = report.PTBTaskName7; } else PTBTaskName7 = " ";
            if (report.PTBSchedStartDate7 != null) { PTBSchedStartDate7 = report.PTBSchedStartDate7; } else PTBSchedStartDate7 = "-";
            if (report.PTBschedCompleteDate7 != null) { PTBschedCompleteDate7 = report.PTBschedCompleteDate7; } else PTBschedCompleteDate7 = "-";
            if (report.PTBStatus7 != null) { PTBStatus7 = report.PTBStatus7; } else PTBStatus7 = " ";
            if (report.PTBPercentComplete7 != null) { PTBPercentComplete7 = report.PTBPercentComplete7; } else PTBPercentComplete7 = " ";
            if (report.PTBActualCompletedate7 != null) { PTBActualCompletedate7 = report.PTBActualCompletedate7; } else PTBActualCompletedate7 = "-";
            if (report.PTBBehindSchedule7 != null) { PTBBehindSchedule7 = report.PTBBehindSchedule7; } else PTBBehindSchedule7 = " ";
            if (report.PTBComments7 != null) { PTBComments7 = report.PTBComments7; } else PTBComments7 = " ";
            if (report.PTBTaskName8 != null) { PTBTaskName8 = report.PTBTaskName8; } else PTBTaskName8 = " ";
            if (report.PTBSchedStartDate8 != null) { PTBSchedStartDate8 = report.PTBSchedStartDate8; } else PTBSchedStartDate8 = "-";
            if (report.PTBschedCompleteDate8 != null) { PTBschedCompleteDate8 = report.PTBschedCompleteDate8; } else PTBschedCompleteDate8 = "-";
            if (report.PTBStatus8 != null) { PTBStatus8 = report.PTBStatus8; } else PTBStatus8 = " ";
            if (report.PTBPercentComplete8 != null) { PTBPercentComplete8 = report.PTBPercentComplete8; } else PTBPercentComplete8 = " ";
            if (report.PTBActualCompletedate8 != null) { PTBActualCompletedate8 = report.PTBActualCompletedate8; } else PTBActualCompletedate8 = "-";
            if (report.PTBBehindSchedule8 != null) { PTBBehindSchedule8 = report.PTBBehindSchedule8; } else PTBBehindSchedule8 = " ";
            if (report.PTBComments8 != null) { PTBComments8 = report.PTBComments8; } else PTBComments8 = " ";
            if (report.PTBTaskName9 != null) { PTBTaskName9 = report.PTBTaskName9; } else PTBTaskName9 = " ";
            if (report.PTBSchedStartDate9 != null) { PTBSchedStartDate9 = report.PTBSchedStartDate9; } else PTBSchedStartDate9 = "-";
            if (report.PTBschedCompleteDate9 != null) { PTBschedCompleteDate9 = report.PTBschedCompleteDate9; } else PTBschedCompleteDate9 = "-";
            if (report.PTBStatus9 != null) { PTBStatus9 = report.PTBStatus9; } else PTBStatus9 = " ";
            if (report.PTBPercentComplete9 != null) { PTBPercentComplete9 = report.PTBPercentComplete9; } else PTBPercentComplete9 = " ";
            if (report.PTBActualCompletedate9 != null) { PTBActualCompletedate9 = report.PTBActualCompletedate9; } else PTBActualCompletedate9 = "-";
            if (report.PTBBehindSchedule9 != null) { PTBBehindSchedule9 = report.PTBBehindSchedule9; } else PTBBehindSchedule9 = " ";
            if (report.PTBComments9 != null) { PTBComments9 = report.PTBComments9; } else PTBComments9 = " ";
            if (report.PTBTaskName10 != null) { PTBTaskName10 = report.PTBTaskName10; } else PTBTaskName10 = " ";
            if (report.PTBSchedStartDate10 != null) { PTBSchedStartDate10 = report.PTBSchedStartDate10; } else PTBSchedStartDate10 = "-";
            if (report.PTBschedCompleteDate10 != null) { PTBschedCompleteDate10 = report.PTBschedCompleteDate10; } else PTBschedCompleteDate10 = "-";
            if (report.PTBStatus10 != null) { PTBStatus10 = report.PTBStatus10; } else PTBStatus10 = " ";
            if (report.PTBPercentComplete10 != null) { PTBPercentComplete10 = report.PTBPercentComplete10; } else PTBPercentComplete10 = " ";
            if (report.PTBActualCompletedate10 != null) { PTBActualCompletedate10 = report.PTBActualCompletedate10; } else PTBActualCompletedate10 = "-";
            if (report.PTBBehindSchedule10 != null) { PTBBehindSchedule10 = report.PTBBehindSchedule10; } else PTBBehindSchedule10 = " ";
            if (report.PTBComments10 != null) { PTBComments10 = report.PTBComments10; } else PTBComments10 = " ";
            if (report.PMDescription1 != null) { PMDescription1 = report.PMDescription1; } else PMDescription1 = " ";
            if (report.PMScheduledDate1 != null) { PMScheduledDate1 = report.PMScheduledDate1; } else PMScheduledDate1 = "-";
            if (report.PMActualDate1 != null) { PMActualDate1 = report.PMActualDate1; } else PMActualDate1 = "-";
            if (report.PMCompleted1 != null) { PMCompleted1 = report.PMCompleted1; } else PMCompleted1 = " ";
            if (report.PMComments1 != null) { PMComments1 = report.PMComments1; } else PMComments1 = " ";
            if (report.PMDescription2 != null) { PMDescription2 = report.PMDescription2; } else PMDescription2 = " ";
            if (report.PMScheduledDate2 != null) { PMScheduledDate2 = report.PMScheduledDate2; } else PMScheduledDate2 = "-";
            if (report.PMActualDate2 != null) { PMActualDate2 = report.PMActualDate2; } else PMActualDate2 = "-";
            if (report.PMCompleted2 != null) { PMCompleted2 = report.PMCompleted2; } else PMCompleted2 = " ";
            if (report.PMComments2 != null) { PMComments2 = report.PMComments2; } else PMComments2 = " ";
            if (report.PMDescription3 != null) { PMDescription3 = report.PMDescription3; } else PMDescription3 = " ";
            if (report.PMScheduledDate3 != null) { PMScheduledDate3 = report.PMScheduledDate3; } else PMScheduledDate3 = "-";
            if (report.PMActualDate3 != null) { PMActualDate3 = report.PMActualDate3; } else PMActualDate3 = "-";
            if (report.PMCompleted3 != null) { PMCompleted3 = report.PMCompleted3; } else PMCompleted3 = " ";
            if (report.PMComments3 != null) { PMComments3 = report.PMComments3; } else PMComments3 = " ";
            if (report.PMDescription4 != null) { PMDescription4 = report.PMDescription4; } else PMDescription4 = " ";
            if (report.PMScheduledDate4 != null) { PMScheduledDate4 = report.PMScheduledDate4; } else PMScheduledDate4 = "-";
            if (report.PMActualDate4 != null) { PMActualDate4 = report.PMActualDate4; } else PMActualDate4 = "-";
            if (report.PMCompleted4 != null) { PMCompleted4 = report.PMCompleted4; } else PMCompleted4 = " ";
            if (report.PMComments4 != null) { PMComments4 = report.PMComments4; } else PMComments4 = " ";
            if (report.PMDescription5 != null) { PMDescription5 = report.PMDescription5; } else PMDescription5 = " ";
            if (report.PMScheduledDate5 != null) { PMScheduledDate5 = report.PMScheduledDate5; } else PMScheduledDate5 = "-";
            if (report.PMActualDate5 != null) { PMActualDate5 = report.PMActualDate5; } else PMActualDate5 = "-";
            if (report.PMCompleted5 != null) { PMCompleted5 = report.PMCompleted5; } else PMCompleted5 = " ";
            if (report.PMComments5 != null) { PMComments5 = report.PMComments5; } else PMComments5 = " ";
            if (report.PMDescription6 != null) { PMDescription6 = report.PMDescription6; } else PMDescription6 = " ";
            if (report.PMScheduledDate6 != null) { PMScheduledDate6 = report.PMScheduledDate6; } else PMScheduledDate6 = "-";
            if (report.PMActualDate6 != null) { PMActualDate6 = report.PMActualDate6; } else PMActualDate6 = "-";
            if (report.PMCompleted6 != null) { PMCompleted6 = report.PMCompleted6; } else PMCompleted6 = " ";
            if (report.PMComments6 != null) { PMComments6 = report.PMComments6; } else PMComments6 = " ";
            if (report.PMDescription7 != null) { PMDescription7 = report.PMDescription7; } else PMDescription7 = " ";
            if (report.PMScheduledDate7 != null) { PMScheduledDate7 = report.PMScheduledDate7; } else PMScheduledDate7 = "-";
            if (report.PMActualDate7 != null) { PMActualDate7 = report.PMActualDate7; } else PMActualDate7 = "-";
            if (report.PMCompleted7 != null) { PMCompleted7 = report.PMCompleted7; } else PMCompleted7 = " ";
            if (report.PMComments7 != null) { PMComments7 = report.PMComments7; } else PMComments7 = " ";
            if (report.PMDescription8 != null) { PMDescription8 = report.PMDescription8; } else PMDescription8 = " ";
            if (report.PMScheduledDate8 != null) { PMScheduledDate8 = report.PMScheduledDate8; } else PMScheduledDate8 = "-";
            if (report.PMActualDate8 != null) { PMActualDate8 = report.PMActualDate8; } else PMActualDate8 = "-";
            if (report.PMCompleted8 != null) { PMCompleted8 = report.PMCompleted8; } else PMCompleted8 = " ";
            if (report.PMComments8 != null) { PMComments8 = report.PMComments8; } else PMComments8 = " ";
            //if (report.PDDeliverableNumber1 != null) { PDDeliverableNumber1 = report.PDDeliverableNumber1; } else PDDeliverableNumber1 = " ";
            //if (report.PDDescription1 != null) { PDDescription1 = report.PDDescription1; } else PDDescription1 = " ";
            //if (report.PDScheduledDate1 != null) { PDScheduledDate1 = report.PDScheduledDate1; } else PDScheduledDate1 = "-";
            //if (report.PDActualDate1 != null) { PDActualDate1 = report.PDActualDate1; } else PDActualDate1 = "-";
            //if (report.PDReportNumberiA1 != null) { PDReportNumberiA1 = report.PDReportNumberiA1; } else PDReportNumberiA1 = " ";
            //if (report.PDRCompleted1 != null) { PDRCompleted1 = report.PDRCompleted1; } else PDRCompleted1 = " ";
            //if (report.PDComments1 != null) { PDComments1 = report.PDComments1; } else PDComments1 = " ";
            //if (report.PDDeliverableNumber2 != null) { PDDeliverableNumber2 = report.PDDeliverableNumber2; } else PDDeliverableNumber2 = " ";
            //if (report.PDDescription2 != null) { PDDescription2 = report.PDDescription2; } else PDDescription2 = " ";
            //if (report.PDScheduledDate2 != null) { PDScheduledDate2 = report.PDScheduledDate2; } else PDScheduledDate2 = "-";
            //if (report.PDActualDate2 != null) { PDActualDate2 = report.PDActualDate2; } else PDActualDate2 = "-";
            //if (report.PDReportNumberiA2 != null) { PDReportNumberiA2 = report.PDReportNumberiA2; } else PDReportNumberiA2 = " ";
            //if (report.PDRCompleted2 != null) { PDRCompleted2 = report.PDRCompleted2; } else PDRCompleted2 = " ";
            //if (report.PDComments2 != null) { PDComments2 = report.PDComments2; } else PDComments2 = " ";
            //if (report.PDDeliverableNumber3 != null) { PDDeliverableNumber3 = report.PDDeliverableNumber3; } else PDDeliverableNumber3 = " ";
            //if (report.PDDescription3 != null) { PDDescription3 = report.PDDescription3; } else PDDescription3 = " ";
            //if (report.PDScheduledDate3 != null) { PDScheduledDate3 = report.PDScheduledDate3; } else PDScheduledDate3 = "-";
            //if (report.PDActualDate3 != null) { PDActualDate3 = report.PDActualDate3; } else PDActualDate3 = "-";
            //if (report.PDReportNumberiA3 != null) { PDReportNumberiA3 = report.PDReportNumberiA3; } else PDReportNumberiA3 = " ";
            //if (report.PDRCompleted3 != null) { PDRCompleted3 = report.PDRCompleted3; } else PDRCompleted3 = " ";
            //if (report.PDComments3 != null) { PDComments3 = report.PDComments3; } else PDComments3 = " ";
            //if (report.PDDeliverableNumber4 != null) { PDDeliverableNumber4 = report.PDDeliverableNumber4; } else PDDeliverableNumber4 = " ";
            //if (report.PDDescription4 != null) { PDDescription4 = report.PDDescription4; } else PDDescription4 = " ";
            //if (report.PDScheduledDate4 != null) { PDScheduledDate4 = report.PDScheduledDate4; } else PDScheduledDate4 = "-";
            //if (report.PDActualDate4 != null) { PDActualDate4 = report.PDActualDate4; } else PDActualDate4 = "-";
            //if (report.PDReportNumberiA4 != null) { PDReportNumberiA4 = report.PDReportNumberiA4; } else PDReportNumberiA4 = " ";
            //if (report.PDRCompleted4 != null) { PDRCompleted4 = report.PDRCompleted4; } else PDRCompleted4 = " ";
            //if (report.PDComments4 != null) { PDComments4 = report.PDComments4; } else PDComments4 = " ";
            //if (report.PDDeliverableNumber5 != null) { PDDeliverableNumber5 = report.PDDeliverableNumber5; } else PDDeliverableNumber5 = " ";
            //if (report.PDDescription5 != null) { PDDescription5 = report.PDDescription5; } else PDDescription5 = " ";
            //if (report.PDScheduledDate5 != null) { PDScheduledDate5 = report.PDScheduledDate5; } else PDScheduledDate5 = "-";
            //if (report.PDActualDate5 != null) { PDActualDate5 = report.PDActualDate5; } else PDActualDate5 = "-";
            //if (report.PDReportNumberiA5 != null) { PDReportNumberiA5 = report.PDReportNumberiA5; } else PDReportNumberiA5 = " ";
            //if (report.PDRCompleted5 != null) { PDRCompleted5 = report.PDRCompleted5; } else PDRCompleted5 = " ";
            //if (report.PDComments5 != null) { PDComments5 = report.PDComments5; } else PDComments5 = " ";
            //if (report.PDDeliverableNumber6 != null) { PDDeliverableNumber6 = report.PDDeliverableNumber6; } else PDDeliverableNumber6 = " ";
            //if (report.PDDescription6 != null) { PDDescription6 = report.PDDescription6; } else PDDescription6 = " ";
            //if (report.PDScheduledDate6 != null) { PDScheduledDate6 = report.PDScheduledDate6; } else PDScheduledDate6 = "-";
            //if (report.PDActualDate6 != null) { PDActualDate6 = report.PDActualDate6; } else PDActualDate6 = "-";
            //if (report.PDReportNumberiA6 != null) { PDReportNumberiA6 = report.PDReportNumberiA6; } else PDReportNumberiA6 = " ";
            //if (report.PDRCompleted6 != null) { PDRCompleted6 = report.PDRCompleted6; } else PDRCompleted6 = " ";
            //if (report.PDComments6 != null) { PDComments6 = report.PDComments6; } else PDComments6 = " ";
            //if (report.PDDeliverableNumber7 != null) { PDDeliverableNumber7 = report.PDDeliverableNumber7; } else PDDeliverableNumber7 = " ";
            //if (report.PDDescription7 != null) { PDDescription7 = report.PDDescription7; } else PDDescription7 = " ";
            //if (report.PDScheduledDate7 != null) { PDScheduledDate7 = report.PDScheduledDate7; } else PDScheduledDate7 = "-";
            //if (report.PDActualDate7 != null) { PDActualDate7 = report.PDActualDate7; } else PDActualDate7 = "-";
            //if (report.PDReportNumberiA7 != null) { PDReportNumberiA7 = report.PDReportNumberiA7; } else PDReportNumberiA7 = " ";
            //if (report.PDRCompleted7 != null) { PDRCompleted7 = report.PDRCompleted7; } else PDRCompleted7 = " ";
            //if (report.PDComments7 != null) { PDComments7 = report.PDComments7; } else PDComments7 = " ";
            //if (report.PDDeliverableNumber8 != null) { PDDeliverableNumber8 = report.PDDeliverableNumber8; } else PDDeliverableNumber8 = " ";
            //if (report.PDDescription8 != null) { PDDescription8 = report.PDDescription8; } else PDDescription8 = " ";
            //if (report.PDScheduledDate8 != null) { PDScheduledDate8 = report.PDScheduledDate8; } else PDScheduledDate8 = "-";
            //if (report.PDActualDate8 != null) { PDActualDate8 = report.PDActualDate8; } else PDActualDate8 = "-";
            //if (report.PDReportNumberiA8 != null) { PDReportNumberiA8 = report.PDReportNumberiA8; } else PDReportNumberiA8 = " ";
            //if (report.PDRCompleted8 != null) { PDRCompleted8 = report.PDRCompleted8; } else PDRCompleted8 = " ";
            //if (report.PDComments8 != null) { PDComments8 = report.PDComments8; } else PDComments8 = " ";
            if (report.RWPRevisionDate1 != null) { RWPRevisionDate1 = report.RWPRevisionDate1; } else RWPRevisionDate1 = "-";
            if (report.RWPDescription1 != null) { RWPDescription1 = report.RWPDescription1; } else RWPDescription1 = " ";
            if (report.RWPFundsAdded1 != null) { RWPFundsAdded1 = report.RWPFundsAdded1; } else RWPFundsAdded1 = " ";
            if (report.RWPTimeExtension1 != null) { RWPTimeExtension1 = report.RWPTimeExtension1; } else RWPTimeExtension1 = " ";
            if (report.RWPRevisionDate2 != null) { RWPRevisionDate2 = report.RWPRevisionDate2; } else RWPRevisionDate2 = "-";
            if (report.RWPDescription2 != null) { RWPDescription2 = report.RWPDescription2; } else RWPDescription2 = " ";
            if (report.RWPFundsAdded2 != null) { RWPFundsAdded2 = report.RWPFundsAdded2; } else RWPFundsAdded2 = " ";
            if (report.RWPTimeExtension2 != null) { RWPTimeExtension2 = report.RWPTimeExtension2; } else RWPTimeExtension2 = " ";
            if (report.RWPRevisionDate3 != null) { RWPRevisionDate3 = report.RWPRevisionDate3; } else RWPRevisionDate3 = "-";
            if (report.RWPDescription3 != null) { RWPDescription3 = report.RWPDescription3; } else RWPDescription3 = " ";
            if (report.RWPFundsAdded3 != null) { RWPFundsAdded3 = report.RWPFundsAdded3; } else RWPFundsAdded3 = " ";
            if (report.RWPTimeExtension3 != null) { RWPTimeExtension3 = report.RWPTimeExtension3; } else RWPTimeExtension3 = " ";
            if (report.RWPRevisionDate4 != null) { RWPRevisionDate4 = report.RWPRevisionDate4; } else RWPRevisionDate4 = "-";
            if (report.RWPDescription4 != null) { RWPDescription4 = report.RWPDescription4; } else RWPDescription4 = " ";
            if (report.RWPFundsAdded4 != null) { RWPFundsAdded4 = report.RWPFundsAdded4; } else RWPFundsAdded4 = " ";
            if (report.RWPTimeExtension4 != null) { RWPTimeExtension4 = report.RWPTimeExtension4; } else RWPTimeExtension4 = " ";
            if (report.RWPRevisionDate5 != null) { RWPRevisionDate5 = report.RWPRevisionDate5; } else RWPRevisionDate5 = "-";
            if (report.RWPDescription5 != null) { RWPDescription5 = report.RWPDescription5; } else RWPDescription5 = " ";
            if (report.RWPFundsAdded5 != null) { RWPFundsAdded5 = report.RWPFundsAdded5; } else RWPFundsAdded5 = " ";
            if (report.RWPTimeExtension5 != null) { RWPTimeExtension5 = report.RWPTimeExtension5; } else RWPTimeExtension5 = " ";
            if (report.RWPRevisionDate6 != null) { RWPRevisionDate6 = report.RWPRevisionDate6; } else RWPRevisionDate6 = "-";
            if (report.RWPDescription6 != null) { RWPDescription6 = report.RWPDescription6; } else RWPDescription6 = " ";
            if (report.RWPFundsAdded6 != null) { RWPFundsAdded6 = report.RWPFundsAdded6; } else RWPFundsAdded6 = " ";
            if (report.RWPTimeExtension6 != null) { RWPTimeExtension6 = report.RWPTimeExtension6; } else RWPTimeExtension6 = " ";
            if (report.RWPRevisionDate7 != null) { RWPRevisionDate7 = report.RWPRevisionDate7; } else RWPRevisionDate7 = "-";
            if (report.RWPDescription7 != null) { RWPDescription7 = report.RWPDescription7; } else RWPDescription7 = " ";
            if (report.RWPFundsAdded7 != null) { RWPFundsAdded7 = report.RWPFundsAdded7; } else RWPFundsAdded7 = " ";
            if (report.RWPTimeExtension7 != null) { RWPTimeExtension7 = report.RWPTimeExtension7; } else RWPTimeExtension7 = " ";
            if (report.OPCDate1 != null) { OPCDate1 = report.OPCDate1; } else OPCDate1 = " ";
            if (report.OPCCommentUpdate1 != null) { OPCCommentUpdate1 = report.OPCCommentUpdate1; } else OPCCommentUpdate1 = " ";
            if (report.OPCDate2 != null) { OPCDate2 = report.OPCDate2; } else OPCDate2 = " ";
            if (report.OPCCommentUpdate2 != null) { OPCCommentUpdate2 = report.OPCCommentUpdate2; } else OPCCommentUpdate2 = " ";
            if (report.OPCDate3 != null) { OPCDate3 = report.OPCDate3; } else OPCDate3 = " ";
            if (report.OPCCommentUpdate3 != null) { OPCCommentUpdate3 = report.OPCCommentUpdate3; } else OPCCommentUpdate3 = " ";
            if (report.OPCDate4 != null) { OPCDate4 = report.OPCDate4; } else OPCDate4 = " ";
            if (report.OPCCommentUpdate4 != null) { OPCCommentUpdate4 = report.OPCCommentUpdate4; } else OPCCommentUpdate4 = " ";
            if (report.OPCDate5 != null) { OPCDate5 = report.OPCDate5; } else OPCDate5 = " ";
            if (report.OPCCommentUpdate5 != null) { OPCCommentUpdate5 = report.OPCCommentUpdate5; } else OPCCommentUpdate5 = " ";
            if (report.OPCDate6 != null) { OPCDate6 = report.OPCDate6; } else OPCDate6 = " ";
            if (report.OPCCommentUpdate6 != null) { OPCCommentUpdate6 = report.OPCCommentUpdate6; } else OPCCommentUpdate6 = " ";
            if (report.OPCDate7 != null) { OPCDate7 = report.OPCDate7; } else OPCDate7 = " ";
            if (report.OPCCommentUpdate7 != null) { OPCCommentUpdate7 = report.OPCCommentUpdate7; } else OPCCommentUpdate7 = " ";
            if (report.OPCDate8 != null) { OPCDate8 = report.OPCDate8; } else OPCDate8 = " ";
            if (report.OPCCommentUpdate8 != null) { OPCCommentUpdate8 = report.OPCCommentUpdate8; } else OPCCommentUpdate8 = " ";
            if (report.OPCDate9 != null) { OPCDate9 = report.OPCDate9; } else OPCDate9 = " ";
            if (report.OPCCommentUpdate9 != null) { OPCCommentUpdate9 = report.OPCCommentUpdate9; } else OPCCommentUpdate9 = " ";
            if (report.OPCDate10 != null) { OPCDate10 = report.OPCDate10; } else OPCDate10 = " ";
            if (report.OPCCommentUpdate10 != null) { OPCCommentUpdate10 = report.OPCCommentUpdate10; } else OPCCommentUpdate10 = " ";
            if (report.OPCDate11 != null) { OPCDate11 = report.OPCDate11; } else OPCDate11 = " ";
            if (report.OPCCommentUpdate11 != null) { OPCCommentUpdate11 = report.OPCCommentUpdate11; } else OPCCommentUpdate11 = " ";
            if (report.OPCDate12 != null) { OPCDate12 = report.OPCDate12; } else OPCDate12 = " ";
            if (report.OPCCommentUpdate12 != null) { OPCCommentUpdate12 = report.OPCCommentUpdate12; } else OPCCommentUpdate12 = " ";
            if (report.ImplementationAssessmentApproval != null) { ImplementationAssessmentApproval = report.ImplementationAssessmentApproval; } else ImplementationAssessmentApproval = " ";
            if (report.ImplementationPlanApproval != null) { ImplementationPlanApproval = report.ImplementationPlanApproval; } else ImplementationPlanApproval = " ";
            if (report.ImplementationStatus != null) { ImplementationStatus = report.ImplementationStatus; } else ImplementationStatus = " ";
            if (report.IRDateofImplement1 != null) { IRDateofImplement1 = report.IRDateofImplement1; } else IRDateofImplement1 = " ";
            if (report.IRDescriptionofImpl1 != null) { IRDescriptionofImpl1 = report.IRDescriptionofImpl1; } else IRDescriptionofImpl1 = " ";
            if (report.IRCostofImplement1 != null) { IRCostofImplement1 = report.IRCostofImplement1; } else IRCostofImplement1 = " ";
            if (report.IRValueofImplement1 != null) { IRValueofImplement1 = report.IRValueofImplement1; } else IRValueofImplement1 = " ";
            if (report.IRDateofImplement2 != null) { IRDateofImplement2 = report.IRDateofImplement2; } else IRDateofImplement2 = " ";
            if (report.IRDescriptionofImpl2 != null) { IRDescriptionofImpl2 = report.IRDescriptionofImpl2; } else IRDescriptionofImpl2 = " ";
            if (report.IRCostofImplement2 != null) { IRCostofImplement2 = report.IRCostofImplement2; } else IRCostofImplement2 = " ";
            if (report.IRValueofImplement2 != null) { IRValueofImplement2 = report.IRValueofImplement2; } else IRValueofImplement2 = " ";
            if (report.IRDateofImplement3 != null) { IRDateofImplement3 = report.IRDateofImplement3; } else IRDateofImplement3 = " ";
            if (report.IRDescriptionofImpl3 != null) { IRDescriptionofImpl3 = report.IRDescriptionofImpl3; } else IRDescriptionofImpl3 = " ";
            if (report.IRCostofImplement3 != null) { IRCostofImplement3 = report.IRCostofImplement3; } else IRCostofImplement3 = " ";
            if (report.IRValueofImplement3 != null) { IRValueofImplement3 = report.IRValueofImplement3; } else IRValueofImplement3 = " ";
            if (report.IRDateofImplement4 != null) { IRDateofImplement4 = report.IRDateofImplement4; } else IRDateofImplement4 = " ";
            if (report.IRDescriptionofImpl4 != null) { IRDescriptionofImpl4 = report.IRDescriptionofImpl4; } else IRDescriptionofImpl4 = " ";
            if (report.IRCostofImplement4 != null) { IRCostofImplement4 = report.IRCostofImplement4; } else IRCostofImplement4 = " ";
            if (report.IRValueofImplement4 != null) { IRValueofImplement4 = report.IRValueofImplement4; } else IRValueofImplement4 = " ";
            if (report.IRDateofImplement5 != null) { IRDateofImplement5 = report.IRDateofImplement5; } else IRDateofImplement5 = " ";
            if (report.IRDescriptionofImpl5 != null) { IRDescriptionofImpl5 = report.IRDescriptionofImpl5; } else IRDescriptionofImpl5 = " ";
            if (report.IRCostofImplement5 != null) { IRCostofImplement5 = report.IRCostofImplement5; } else IRCostofImplement5 = " ";
            if (report.IRValueofImplement5 != null) { IRValueofImplement5 = report.IRValueofImplement5; } else IRValueofImplement5 = " ";
            if (report.IRDateofImplement6 != null) { IRDateofImplement6 = report.IRDateofImplement6; } else IRDateofImplement6 = " ";
            if (report.IRDescriptionofImpl6 != null) { IRDescriptionofImpl6 = report.IRDescriptionofImpl6; } else IRDescriptionofImpl6 = " ";
            if (report.IRCostofImplement6 != null) { IRCostofImplement6 = report.IRCostofImplement6; } else IRCostofImplement6 = " ";
            if (report.IRValueofImplement6 != null) { IRValueofImplement6 = report.IRValueofImplement6; } else IRValueofImplement6 = " ";
            #endregion
            #region set instance vars to zero
            status1 = " ";
            status2 = " ";
            status3 = " ";
            status4 = " ";
            status5 = " ";
            status6 = " ";
            status7 = " ";
            status8 = " ";
            status9 = " ";
            status10 = " ";

            progress1 = " ";
            progress2 = " ";
            progress3 = " ";
            progress4 = " ";
            progress5 = " ";
            progress6 = " ";
            progress7 = " ";
            progress8 = " ";
            progress9 = " ";
            progress10 = " ";

            task1 = " ";
            task2 = " ";
            task3 = " ";
            task4 = " ";
            task5 = " ";
            task6 = " ";
            task7 = " ";
            task8 = " ";
            task9 = " ";
            task10 = " ";
            format = "MMddyyyy";


            task1startdate = " ";
            task2startdate = " ";
            task3startdate = " ";
            task4startdate = " ";
            task5startdate = " ";
            task6startdate = " ";
            task7startdate = " ";
            task8startdate = " ";
            task9startdate = " ";
            task10startdate = " ";

            task1actualdate = " ";
            task2actualdate = " ";
            task3actualdate = " ";
            task4actualdate = " ";
            task5actualdate = " ";
            task6actualdate = " ";
            task7actualdate = " ";
            task8actualdate = " ";
            task9actualdate = " ";
            task10actualdate = " ";

            TaskisLate1 = "Auto";
            TaskisLate2 = "Auto";
            TaskisLate3 = "Auto";
            TaskisLate4 = "Auto";
            TaskisLate5 = "Auto";
            TaskisLate6 = "Auto";
            TaskisLate7 = "Auto";
            TaskisLate8 = "Auto";

            MilestoneisLate1 = "Auto";
            MilestoneisLate2 = "Auto";
            MilestoneisLate3 = "Auto";
            MilestoneisLate4 = "Auto";
            MilestoneisLate5 = "Auto";
            MilestoneisLate6 = "Auto";
            MilestoneisLate7 = "Auto";
            MilestoneisLate8 = "Auto";


            billedthisqtr = 0;  //decimal






            if (report.BilledthisQtr != null)
            {
                billedthisqtr = decimal.Parse(report.BilledthisQtr, System.Globalization.CultureInfo.InvariantCulture);

            }
            //else
            //{
            //    billedthisqtr = 0;
            //}

            #endregion
            #region Proj milestones, budget and status logic
            if (report.PMCompleted1 == "Yes")
            {
                //  projectmilestone1b = " ";
                projectmilestone1 = " " + rptPMDescript1 + "  Completed: " + rptPMActualDate1 + "  " + report.PMComments1 + " \n";
            }
            else
            {
                // projectmilestone1b = " ";
                projectmilestone1 = " " + rptPMDescript1 + "  " + report.PMComments1 + " \n";
            }

            if (report.PMCompleted2 == "Yes")
            {
                //projectmilestone2b = " ";
                projectmilestone2 = " " + rptPMDescript2 + "   Completed: " + rptPMActualDate2 + "  " + report.PMComments2 + " \n";
            }
            else
            {
                //projectmilestone2b = " ";
                projectmilestone2 = " " + rptPMDescript2 + "  " + report.PMComments2 + " \n";
            }

            if (report.PMCompleted3 == "Yes")
            {
                //projectmilestone3b = " ";
                projectmilestone3 = " " + rptPMDescript3 + "   Completed: " + rptPMActualDate3 + "  " + report.PMComments3 + " \n";
            }

            else
            {
                //projectmilestone3b = " ";
                projectmilestone3 = " " + rptPMDescript3 + "  " + report.PMComments3 + " \n";
            }

            if (report.PMCompleted4 == "Yes")
            {
                // projectmilestone4b = " ";
                projectmilestone4 = " " + rptPMDescript4 + "   Completed: " + rptPMActualDate4 + "  " + report.PMComments4 + " \n";
            }

            else
            {
                // projectmilestone4b = " ";
                projectmilestone4 = " " + rptPMDescript4 + "  " + report.PMComments4 + " \n";
            }
            if (report.PMCompleted5 == "Yes")
            {
                // projectmilestone5b = " ";
                projectmilestone5 = " " + rptPMDescript5 + " Completed: " + rptPMActualDate5 + "  " + report.PMComments5 + " \n";
            }

            else
            {
                // projectmilestone5b = " ";
                projectmilestone5 = " " + rptPMDescript5 + "  " + report.PMComments5 + " \n";
            }

            if (report.PMCompleted6 == "Yes")
            {
                //projectmilestone6b = " ";
                projectmilestone6 = " " + rptPMDescript6 + " Completed: " + rptPMActualDate6 + "  " + report.PMComments6 + " \n";
            }

            else
            {
                // projectmilestone6b = " ";
                projectmilestone6 = " " + rptPMDescript6 + "  " + report.PMComments6 + " \n";
            }

            if (report.PMCompleted7 == "Yes")
            {
                //  projectmilestone7b = " ";
                projectmilestone7 = " " + rptPMDescript7 + " Completed: " + rptPMActualDate7 + "  " + report.PMComments7 + " \n";
            }

            else
            {
                //  projectmilestone7b = " ";
                projectmilestone7 = " " + rptPMDescript7 + "  " + report.PMComments7 + " \n";
            }

            if (report.PMCompleted8 == "Yes")
            {
                //  projectmilestone8b = " ";
                projectmilestone8 = " " + rptPMDescript8 + " Completed: " + rptPMActualDate8 + "  " + report.PMComments8 + " \n";
            }

            else
            {
                //  projectmilestone8b = "•  ";
                projectmilestone8 = " " + rptPMDescript8 + "  " + report.PMComments8 + " \n";
            }






            string ProjectMilestonesAccompl = reportA.ProjectMilestonesAccompl;  //projectmilestone1b + projectmilestone1 + projectmilestone2b + projectmilestone2 + projectmilestone3b + projectmilestone3 + projectmilestone4b + projectmilestone4 + projectmilestone5b + projectmilestone5 + projectmilestone6b + projectmilestone6 + projectmilestone7b + projectmilestone7 + projectmilestone8b + projectmilestone8;











            if (report.PBFiscalYr1 != null)
            {
                rptFiscalYr1 = report.PBFiscalYr1;
            }
            else
            {
                rptFiscalYr1 = " ";
            }

            if (report.PBFiscalYr2 != null)
            {
                rptFiscalYr2 = report.PBFiscalYr2;
            }
            else
            {
                rptFiscalYr2 = " ";
            }

            if (report.PBFiscalYr3 != null)
            {
                rptFiscalYr3 = report.PBFiscalYr3;
            }
            else
            {
                rptFiscalYr3 = " ";
            }

            if (report.PBFiscalYr4 != null)
            {
                rptFiscalYr4 = report.PBFiscalYr4;
            }
            else
            {
                rptFiscalYr4 = " ";
            }

            if (report.PBFiscalYr5 != null)
            {
                rptFiscalYr5 = report.PBFiscalYr5;
            }
            else
            {
                rptFiscalYr5 = " ";
            }

            if (report.PBFiscalYr6 != null)
            {
                rptFiscalYr6 = report.PBFiscalYr6;
            }
            else
            {
                rptFiscalYr6 = " ";
            }

            if (report.PBFiscalYr7 != null)
            {
                rptFiscalYr7 = report.PBFiscalYr7;
            }
            else
            {
                rptFiscalYr7 = " ";
            }





            if (rptBudgetedAmt1.Length >= 2 && rptBudgetedAmt1 != "0") //  = report.PBBudgetedAmt1;
                rptbudgamt1 = decimal.Parse(rptBudgetedAmt1, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt32(rptBudgetedAmt2);



            if (rptBudgetedAmt2.Length >= 2 && rptBudgetedAmt2 != "0")// rptBudgetedAmt2 = report.PBBudgetedAmt2;
                rptbudgamt2 = decimal.Parse(rptBudgetedAmt2, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt32(rptBudgetedAmt2);


            if (rptBudgetedAmt3.Length >= 2 && rptBudgetedAmt3 != "0")// rptBudgetedAmt3 = report.PBBudgetedAmt3;
                rptbudgamt3 = decimal.Parse(rptBudgetedAmt3, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt33(rptBudgetedAmt3);


            if (rptBudgetedAmt4.Length >= 2 && rptBudgetedAmt4 != "0")//rptBudgetedAmt4 = report.PBBudgetedAmt4;
                rptbudgamt4 = decimal.Parse(rptBudgetedAmt4, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt34(rptBudgetedAmt4);


            if (rptBudgetedAmt5.Length >= 2 && rptBudgetedAmt5 != "0")// rptBudgetedAmt5 = report.PBBudgetedAmt5;
                rptbudgamt5 = decimal.Parse(rptBudgetedAmt5, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt35(rptBudgetedAmt5);


            if (rptBudgetedAmt6.Length >= 2 && rptBudgetedAmt6 != "0")//  rptBudgetedAmt6 = report.PBBudgetedAmt6;
                rptbudgamt6 = decimal.Parse(rptBudgetedAmt6, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt36(rptBudgetedAmt6);


            if (rptBudgetedAmt7.Length >= 2 && rptBudgetedAmt7 != "0")//  rptBudgetedAmt7 = report.PBBudgetedAmt7;
                rptbudgamt7 = decimal.Parse(rptBudgetedAmt7, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);



            ///add up the budget column save to rptTotal1
            rptTotal1 = rptbudgamt1 + rptbudgamt2 + rptbudgamt3 + rptbudgamt4 + rptbudgamt5 + rptbudgamt6 + rptbudgamt7;

            ////
            //if (rptBudgetedAmt1.Length >= 2 && rptBudgetedAmt1 != " ")
            if (rptActualExp1.Length > 2 && rptActualExp1 != " ") // = report.PBActualExpended1;
                rptActexp1 = decimal.Parse(rptActualExp1, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);

            if (rptActualExp2.Length > 2 && rptActualExp2 != " ") //rptActualExp2 = report.PBActualExpended2;
                rptActexp2 = decimal.Parse(rptActualExp2, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            if (rptActualExp3.Length > 2 && rptActualExp3 != " ")// rptActualExp3 = report.PBActualExpended3;
                rptActexp3 = decimal.Parse(rptActualExp3, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            if (rptActualExp4.Length > 2 && rptActualExp4 != " ")//  rptActualExp4 = report.PBActualExpended4;
                rptActexp4 = decimal.Parse(rptActualExp4, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            if (rptActualExp5.Length > 2 && rptActualExp5 != " ")//rptActualExp5 = report.PBActualExpended5;
                rptActexp5 = decimal.Parse(rptActualExp5, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            if (rptActualExp6.Length > 2 && rptActualExp6 != " ")//rptActualExp6 = report.PBActualExpended6;
                rptActexp6 = decimal.Parse(rptActualExp6, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            if (rptActualExp7.Length > 2 && rptActualExp7 != " ")//rptActualExp7 = report.PBActualExpended7;
                rptActexp7 = decimal.Parse(rptActualExp7, System.Globalization.CultureInfo.InvariantCulture); //System.Convert.ToInt37(rptBudgetedAmt7);


            //create the Sum for the Spent column
            rptTotal2 = rptActexp1 +
                         rptActexp2 +
                         rptActexp3 +
                         rptActexp4 +
                         rptActexp5 +
                         rptActexp6 +
                         rptActexp7;
            rptTotalSpent = ConvToDollar(rptTotal2);  //r9c3

            rptRemaining1 = ConvToDollar(rptremainTotal1 = (rptbudgamt1 - rptActexp1));
            rptRemaining2 = ConvToDollar(rptremainTotal2 = (rptbudgamt2 - rptActexp2));
            rptRemaining3 = ConvToDollar(rptremainTotal3 = (rptbudgamt3 - rptActexp3));
            rptRemaining4 = ConvToDollar(rptremainTotal4 = (rptbudgamt4 - rptActexp4));
            rptRemaining5 = ConvToDollar(rptremainTotal5 = (rptbudgamt5 - rptActexp5));
            rptRemaining6 = ConvToDollar(rptremainTotal6 = (rptbudgamt6 - rptActexp6));
            rptRemaining7 = ConvToDollar(rptremainTotal7 = (rptbudgamt7 - rptActexp7));

            //create the Sum for the remain column
            rptTotal3 = rptremainTotal1 +
                        rptremainTotal2 +
                        rptremainTotal3 +
                        rptremainTotal4 +
                        rptremainTotal5 +
                        rptremainTotal6 +
                        rptremainTotal7;

            rptTotalRemaining = ConvToDollar(rptTotal3);

            #region Tasks and Status logic
            if (report.PTBschedCompleteDate1 != null && report.PTBschedCompleteDate1.Length >= 6)
            {
                task1startdate = DateTime.Parse(report.PTBschedCompleteDate1).ToShortDateString();
            }
            else
            {
                task1startdate = " - ";
            }

            if (report.PTBschedCompleteDate2 != null && report.PTBschedCompleteDate2.Length >= 6)
            {
                task2startdate = DateTime.Parse(report.PTBschedCompleteDate2).ToShortDateString();

            }
            else
            {
                task2startdate = " - ";
            }

            if (report.PTBschedCompleteDate3 != null && report.PTBschedCompleteDate3.Length >= 6)
            {
                task3startdate = DateTime.Parse(report.PTBschedCompleteDate3).ToShortDateString();

            }
            else
            {
                task3startdate = " - ";
            }

            if (report.PTBschedCompleteDate4 != null && report.PTBschedCompleteDate4.Length >= 6)
            {
                task4startdate = DateTime.Parse(report.PTBschedCompleteDate4).ToShortDateString();

            }
            else
            {
                task4startdate = " - ";
            }

            if (report.PTBschedCompleteDate5 != null && report.PTBschedCompleteDate5.Length >= 6)
            {
                task5startdate = DateTime.Parse(report.PTBschedCompleteDate5).ToShortDateString();

            }
            else
            {
                task5startdate = " - ";
            }

            if (report.PTBschedCompleteDate6 != null && report.PTBschedCompleteDate6.Length >= 6)
            {
                task6startdate = DateTime.Parse(report.PTBschedCompleteDate6).ToShortDateString();

            }
            else
            {
                task6startdate = " - ";
            }

            if (report.PTBschedCompleteDate7 != null && report.PTBschedCompleteDate7.Length >= 6)
            {
                task7startdate = DateTime.Parse(report.PTBschedCompleteDate7).ToShortDateString();

            }
            else
            {
                task7startdate = " - ";
            }

            if (report.PTBschedCompleteDate8 != null && report.PTBschedCompleteDate8.Length >= 6)
            {
                task8startdate = DateTime.Parse(report.PTBschedCompleteDate8).ToShortDateString();

            }
            else
            {
                task8startdate = " - ";
            }

            if (report.PTBschedCompleteDate9 != null && report.PTBschedCompleteDate9.Length >= 6)
            {
                task9startdate = DateTime.Parse(report.PTBschedCompleteDate9).ToShortDateString();

            }
            else
            {
                task9startdate = " - ";
            }

            if (report.PTBschedCompleteDate10 != null && report.PTBschedCompleteDate10.Length >= 6)
            {
                task10startdate = DateTime.Parse(report.PTBschedCompleteDate10).ToShortDateString();

            }
            else
            {
                task10startdate = " - ";
            }

            if (report.PTBActualCompletedate1 != null && report.PTBActualCompletedate1.Length >= 6)
            {
                task1actualdate = DateTime.Parse(report.PTBActualCompletedate1).ToShortDateString();
            }
            else
            {
                task1actualdate = " - ";
            }

            if (report.PTBActualCompletedate2 != null && report.PTBActualCompletedate2.Length >= 6)
            {
                task2actualdate = DateTime.Parse(report.PTBActualCompletedate2).ToShortDateString();

            }
            else
            {
                task2actualdate = " - ";
            }
            if (report.PTBActualCompletedate3 != null && report.PTBActualCompletedate3.Length >= 6)
            {
                task3actualdate = DateTime.Parse(report.PTBActualCompletedate3).ToShortDateString();
            }
            else
            {
                task3actualdate = " - ";
            }

            if (report.PTBActualCompletedate4 != null && report.PTBActualCompletedate4.Length >= 6)
            {
                task4actualdate = DateTime.Parse(report.PTBActualCompletedate4).ToShortDateString();
            }
            else
            {
                task4actualdate = " - ";
            }

            if (report.PTBActualCompletedate5 != null && report.PTBActualCompletedate5.Length >= 6)
            {
                task5actualdate = DateTime.Parse(report.PTBActualCompletedate5).ToShortDateString();
            }
            else
            {
                task5actualdate = " - ";
            }

            if (report.PTBActualCompletedate6 != null && report.PTBActualCompletedate6.Length >= 6)
            {
                task6actualdate = DateTime.Parse(report.PTBActualCompletedate6).ToShortDateString();
            }
            else
            {
                task6actualdate = " - ";
            }

            if (report.PTBActualCompletedate7 != null && report.PTBActualCompletedate7.Length >= 6)
            {
                task7actualdate = DateTime.Parse(report.PTBActualCompletedate7).ToShortDateString();
            }
            else
            {
                task7actualdate = " - ";
            }

            if (report.PTBActualCompletedate8 != null && report.PTBActualCompletedate8.Length >= 6)
            {
                task8actualdate = DateTime.Parse(report.PTBActualCompletedate8).ToShortDateString();

            }
            else
            {
                task8actualdate = " - ";
            }

            if (report.PTBActualCompletedate9 != null && report.PTBActualCompletedate9.Length >= 6)
            {
                task9actualdate = DateTime.Parse(report.PTBActualCompletedate9).ToShortDateString();
            }
            else
            {
                task9actualdate = " - ";
            }

            if (report.PTBActualCompletedate10 != null && report.PTBActualCompletedate10.Length >= 6)
            {
                task10actualdate = DateTime.Parse(report.PTBActualCompletedate10).ToShortDateString();
            }
            else
            {
                task10actualdate = " - ";
            }

            if (report.PTBTaskName1 != null) //is the field used or not? if not dont fill in %
            {
                progress1 = report.PTBPercentComplete1 + "%";
                status1 = report.PTBStatus1;
            }
            else progress1 = " - ";

            if (report.PTBTaskName2 != null) //is the field used or not? if not dont fill in %
            {
                progress2 = report.PTBPercentComplete2 + "%";
                status2 = report.PTBStatus2;
            }
            else progress2 = " - ";

            if (report.PTBTaskName3 != null) //is the field used or not? if not dont fill in %
            {
                progress3 = report.PTBPercentComplete3 + "%";
                status3 = report.PTBStatus3;
            }
            else progress3 = " - ";

            if (report.PTBTaskName4 != null) //is the field used or not? if not dont fill in %
            {
                progress4 = report.PTBPercentComplete4 + "%";
                status4 = report.PTBStatus4;
            }
            else progress4 = " - ";

            if (report.PTBTaskName5 != null) //is the field used or not? if not dont fill in %
            {
                progress5 = report.PTBPercentComplete5 + "%";
                status5 = report.PTBStatus5;
            }
            else progress5 = " - ";

            if (report.PTBTaskName6 != null) //is the field used or not? if not dont fill in %
            {
                progress6 = report.PTBPercentComplete6 + "%";
                status6 = report.PTBStatus6;
            }
            else progress6 = " - ";

            if (report.PTBTaskName7 != null) //is the field used or not? if not dont fill in %
            {
                progress7 = report.PTBPercentComplete7 + "%";
                status7 = report.PTBStatus7;
            }
            else progress7 = " - ";

            if (report.PTBTaskName8 != null) //is the field used or not? if not dont fill in %
            {
                progress8 = report.PTBPercentComplete8 + "%";
                status8 = report.PTBStatus8;
            }
            else progress8 = " - ";

            if (report.PTBTaskName9 != null) //is the field used or not? if not dont fill in %
            {
                progress9 = report.PTBPercentComplete9 + "%";
                status9 = report.PTBStatus9;
            }
            else progress9 = " - ";

            if (report.PTBTaskName10 != null) //is the field used or not? if not dont fill in %
            {
                progress10 = report.PTBPercentComplete10 + "%";
                status10 = report.PTBStatus10;
            }
            else progress10 = " - ";




            //if (report.ProjEntity != null)
            //{
                if (report.ProjType != null)
                {
                    if (report.ProjType == "SPR")
                    {
                        projectType = "KYSPR";
                    }
                    else { projectType = report.ProjType; } // use KYSPR if its a KTC SPR project
                }
                else { projectType = " "; }  //means projtype is null, so put blank
            //}
            //else
            //{
            //    if (report.ProjType != null)
            //    {
            //        projectType = report.ProjType;
            //    }  //projentity is null so
            //    else { projectType = " "; }
            //}
            // string dtn = quarterending;
            //  Take the value of Quarter Ending, convert it into a formatted datetime object to use as the file name.
            DateTime datetimeqtr;
            string str;

            if (DateTime.TryParse(quarterending, out datetimeqtr))
            {
                // Keep the original code but wrap in a test to ensure the format is correct. Problem was null reference if Qtr End date not used
                // datetimeqtr is not used.
                DateTime dtn = Convert.ToDateTime(quarterending);
                str = dtn.ToString("yyyyMMdd");
            }

            else
            {
                str = "-";
            }
                
            outputfileName = str + projectType + report.ProjNumber + ".docx";  // generated report name

            if (report.PTBBehindSchedule1 == null) //.Length == 0)
            {
                status1 = " - ";
            }
            else if (report.PTBBehindSchedule1.Contains("Yes")) status1 += " Behind Schedule";
            // else status1 = "On Schedule";

            if (report.PTBBehindSchedule2 == null)
            {
                status2 = " - ";
            }
            else if (report.PTBBehindSchedule2.Contains("Yes")) status2 += " Behind Schedule";
            // else status2 = "On Schedule";

            if (report.PTBBehindSchedule3 == null)
            {
                status3 = " - ";
            }
            else if (report.PTBBehindSchedule3.Contains("Yes")) status3 += " Behind Schedule";
            // else status3 = "On Schedule";

            if (report.PTBBehindSchedule4 == null)
            {
                status4 = " - ";
            }
            else if (report.PTBBehindSchedule4.Contains("Yes")) status4 += " Behind Schedule";
            // else status4 = "On Schedule";

            if (report.PTBBehindSchedule5 == null)
            {
                status5 = " - ";
            }
            else if (report.PTBBehindSchedule5.Contains("Yes")) status5 += " Behind Schedule";
            //else status5 = "On Schedule";

            if (report.PTBBehindSchedule6 == null)
            {
                status6 = " - ";
            }
            else if (report.PTBBehindSchedule6.Contains("Yes")) status6 += " Behind Schedule";
            // else status6 = "On Schedule";

            if (report.PTBBehindSchedule7 == null)
            {
                status7 = " - ";
            }
            else if (report.PTBBehindSchedule7.Contains("Yes")) status7 += " Behind Schedule";
            // else status7 = "On Schedule";

            if (report.PTBBehindSchedule8 == null)
            {
                status8 = " - ";
            }
            else if (report.PTBBehindSchedule8.Contains("Yes")) status8 += " Behind Schedule";
            // else status8 = "On Schedule";

            if (report.PTBBehindSchedule9 == null)
            {
                status9 = " - ";
            }
            else if (report.PTBBehindSchedule9.Contains("Yes")) status9 += " Behind Schedule";
            // else status9 = "On Schedule";

            if (report.PTBBehindSchedule10 == null)
            {
                status10 = " - ";
            }
            else if (report.PTBBehindSchedule10.Contains("Yes")) status10 += " Behind Schedule";
            // else status10 = "On Schedule";





            if (report.PTBPercentComplete1 == null) { status1 = " - "; }
            else if (report.PTBPercentComplete1.Contains("100"))
            {
                status1 = "Complete";
            }
            if (report.PTBPercentComplete2 == null) { status2 = " - "; }
            else if (report.PTBPercentComplete2.Contains("100"))
            {
                status2 = "Complete";
            }
            if (report.PTBPercentComplete3 == null) { status3 = " - "; }
            else if (report.PTBPercentComplete3.Contains("100"))
            {
                status3 = "Complete";
            }
            if (report.PTBPercentComplete4 == null) { status4 = " - "; }
            else if (report.PTBPercentComplete4.Contains("100"))// == "100")
            {
                status4 = "Complete";
            }
            if (report.PTBPercentComplete5 == null) { status5 = " - "; }
            else if (report.PTBPercentComplete5.Contains("100"))// == "100")
            {
                status5 = "Complete";
            }
            if (report.PTBPercentComplete6 == null) { status6 = " - "; }
            else if (report.PTBPercentComplete6.Contains("100"))// == "100")
            {
                status6 = "Complete";
            }
            if (report.PTBPercentComplete7 == null) { status7 = " - "; }
            else if (report.PTBPercentComplete7.Contains("100"))// == "100")
            {
                status7 = "Complete";
            }
            if (report.PTBPercentComplete8 == null) { status8 = " - "; }
            else if (report.PTBPercentComplete8.Contains("100"))// == "100")
            {
                status8 = "Complete";
            }
            if (report.PTBPercentComplete9 == null) { status9 = " - "; }
            else if (report.PTBPercentComplete9.Contains("100"))// == "100")
            {
                status9 = "Complete";
            }
            if (report.PTBPercentComplete10 == null) { status10 = " - "; }
            else if (report.PTBPercentComplete10.Contains("100"))// == "100")
            {
                status10 = "Complete";
            }
            #endregion
            #endregion

            ProjReportAs projRas = new ProjReportAs();
            //***********************************************************************
            // calculation for the work accomplished, center bar chart figure
            //  make them the percent multiplier, or if no percent complete its zero
            //
            //***********************************************************************
            double ptaskcomplete1 = Convert.ToDouble(report.PTBPercentComplete1);
            double ptaskcomplete2 = Convert.ToDouble(report.PTBPercentComplete2);
            double ptaskcomplete3 = Convert.ToDouble(report.PTBPercentComplete3);
            double ptaskcomplete4 = Convert.ToDouble(report.PTBPercentComplete4);
            double ptaskcomplete5 = Convert.ToDouble(report.PTBPercentComplete5);
            double ptaskcomplete6 = Convert.ToDouble(report.PTBPercentComplete6);
            double ptaskcomplete7 = Convert.ToDouble(report.PTBPercentComplete7);
            double ptaskcomplete8 = Convert.ToDouble(report.PTBPercentComplete8);
            double ptaskcomplete9 = Convert.ToDouble(report.PTBPercentComplete9);
            double ptaskcomplete10 = Convert.ToDouble(report.PTBPercentComplete10);

            if (ptaskcomplete1 > 0) { ptaskcomplete1 /= 100; } else { ptaskcomplete1 = 0; }
            if (ptaskcomplete2 > 0) { ptaskcomplete2 /= 100; } else { ptaskcomplete2 = 0; }
            if (ptaskcomplete3 > 0) { ptaskcomplete3 /= 100; } else { ptaskcomplete3 = 0; }
            if (ptaskcomplete4 > 0) { ptaskcomplete4 /= 100; } else { ptaskcomplete4 = 0; }
            if (ptaskcomplete5 > 0) { ptaskcomplete5 /= 100; } else { ptaskcomplete5 = 0; }
            if (ptaskcomplete6 > 0) { ptaskcomplete6 /= 100; } else { ptaskcomplete6 = 0; }
            if (ptaskcomplete7 > 0) { ptaskcomplete7 /= 100; } else { ptaskcomplete7 = 0; }
            if (ptaskcomplete8 > 0) { ptaskcomplete8 /= 100; } else { ptaskcomplete8 = 0; }
            if (ptaskcomplete9 > 0) { ptaskcomplete9 /= 100; } else { ptaskcomplete9 = 0; }
            if (ptaskcomplete10 > 0) { ptaskcomplete10 /= 100; } else { ptaskcomplete10 = 0; }


            double peffort1 = Convert.ToDouble(report.PTBpercentEffort1);
            double peffort2 = Convert.ToDouble(report.PTBpercentEffort2);
            double peffort3 = Convert.ToDouble(report.PTBpercentEffort3);
            double peffort4 = Convert.ToDouble(report.PTBpercentEffort4);
            double peffort5 = Convert.ToDouble(report.PTBpercentEffort5);
            double peffort6 = Convert.ToDouble(report.PTBpercentEffort6);
            double peffort7 = Convert.ToDouble(report.PTBpercentEffort7);
            double peffort8 = Convert.ToDouble(report.PTBpercentEffort8);
            double peffort9 = Convert.ToDouble(report.PTBpercentEffort9);
            double peffort10 = Convert.ToDouble(report.PTBpercentEffort10);


            double preslt1 = Math.Round((peffort1 * ptaskcomplete1));
            double preslt2 = Math.Round((peffort2 * ptaskcomplete2));
            double preslt3 = Math.Round((peffort3 * ptaskcomplete3));
            double preslt4 = Math.Round((peffort4 * ptaskcomplete4));
            double preslt5 = Math.Round((peffort5 * ptaskcomplete5));
            double preslt6 = Math.Round((peffort6 * ptaskcomplete6));
            double preslt7 = Math.Round((peffort7 * ptaskcomplete7));
            double preslt8 = Math.Round((peffort8 * ptaskcomplete8));
            double preslt9 = Math.Round((peffort9 * ptaskcomplete9));
            double preslt10 = Math.Round((peffort10 * ptaskcomplete10));

            double presltsum = preslt1 + preslt2 + preslt3 + preslt4 + preslt5 + preslt6 + preslt7 + preslt8 + preslt9 + preslt10;
            if (presltsum >= 100) { presltsum = 100; }
            projRas.WorkAccomplished = presltsum.ToString();

            //*************************************************************************
            // calculation for the horiz bar chart top figure, % of time used
            //
            //
            //*************************************************************************
            DateTime schendd = new DateTime();
            DateTime schstard = new DateTime();

            schendd = Convert.ToDateTime(report.SchEndDate);
            schstard = Convert.ToDateTime(report.StartDate);
            DateTime datetoday = new DateTime();
            datetoday = DateTime.Now;

            DateTime qtrEnd = new DateTime();
            //  TimeSpan forTime = new TimeSpan();
            //  TimeSpan forTimedenom = new TimeSpan();

            qtrEnd = Convert.ToDateTime(report.QtrEnding);






            TimeSpan duration = schendd.Subtract(schstard);
            TimeSpan actualtimeusedtonow = new TimeSpan();

            actualtimeusedtonow = schendd - qtrEnd;
            if (actualtimeusedtonow.Days < 0)
            {
                //means its overdue
                projRas.ProjectOverdue = "True";
            }
            else { projRas.ProjectOverdue = "False"; }

            double xx = 0;
            double xy = 0;
            string answer;
            double plotTimeElapsed;

            xx = (duration.Days - actualtimeusedtonow.Days);
            xy = (xx / duration.Days) * 100;
            //   if (xy > 100) { xy = 100; }  // set this so chart cannot exceed 100%
            plotTimeElapsed = Math.Round(xy);
            answer = Math.Round(xy).ToString();

            projRas.TimeElapsed = answer; // Math.Round((((duration.Days - actualtimeusedtonow.Days) / duration.Days) * 10)).ToString();

            //***********************************************************************************
            //  'Funding used' calculation for the graph in the web page
            //
            //
            //***********************************************************************************

            double Bybud1v = Convert.ToDouble(report.PBBudgetedAmt1);
            double Bybud2v = Convert.ToDouble(report.PBBudgetedAmt2);
            double Bybud3v = Convert.ToDouble(report.PBBudgetedAmt3);
            double Bybud4v = Convert.ToDouble(report.PBBudgetedAmt4);
            double Bybud5v = Convert.ToDouble(report.PBBudgetedAmt5);
            double Bybud6v = Convert.ToDouble(report.PBBudgetedAmt6);
            double Bybud7v = Convert.ToDouble(report.PBBudgetedAmt7);

            double Fyspent1v = Convert.ToDouble(report.PBActualExpended1);
            double Fyspent2v = Convert.ToDouble(report.PBActualExpended2);
            double Fyspent3v = Convert.ToDouble(report.PBActualExpended3);
            double Fyspent4v = Convert.ToDouble(report.PBActualExpended4);
            double Fyspent5v = Convert.ToDouble(report.PBActualExpended5);
            double Fyspent6v = Convert.ToDouble(report.PBActualExpended6);
            double Fyspent7v = Convert.ToDouble(report.PBActualExpended7);

            double Cumbud1v = Bybud1v;
            double Cumbud2v = Bybud1v + Bybud2v;
            double Cumbud3v = Bybud1v + Bybud2v + Bybud3v;
            double Cumbud4v = Bybud1v + Bybud2v + Bybud3v + Bybud4v;
            double Cumbud5v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v;
            double Cumbud6v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v + Bybud6v;
            double Cumbud7v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v + Bybud6v + Bybud7v;

            double Cumspent1v = Fyspent1v;
            double Cumspent2v = Fyspent1v + Fyspent2v;
            double Cumspent3v = Fyspent1v + Fyspent2v + Fyspent3v;
            double Cumspent4v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v;
            double Cumspent5v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v;
            double Cumspent6v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v + Fyspent6v;
            double Cumspent7v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v + Fyspent6v + Fyspent7v;

            double fundused = 0;
            if (Cumbud7v == 0 && Cumspent7v != 0) { Cumbud7v = Cumspent7v; }
            if (Cumspent7v != 0) { fundused = Math.Round((Cumspent7v / Cumbud7v) * 100); }


            //  double fundused = Math.Round((Cumspent7v / Cumbud7v) * 100);
            //   if (fundused >= 100) { fundused = 100; }
            projRas.MoneySpent = fundused.ToString();

            double pbactex1 = Convert.ToDouble(report.PBActualExpended1);
            double pbactex2 = Convert.ToDouble(report.PBActualExpended2);
            double pbactex3 = Convert.ToDouble(report.PBActualExpended3);
            double pbactex4 = Convert.ToDouble(report.PBActualExpended4);
            double pbactex5 = Convert.ToDouble(report.PBActualExpended5);
            double pbactex6 = Convert.ToDouble(report.PBActualExpended6);
            double pbactex7 = Convert.ToDouble(report.PBActualExpended7);

            double pbtotalbudg1 = Convert.ToDouble(report.PBBudgetedAmt1);
            double pbtotalbudg2 = Convert.ToDouble(report.PBBudgetedAmt2);
            double pbtotalbudg3 = Convert.ToDouble(report.PBBudgetedAmt3);
            double pbtotalbudg4 = Convert.ToDouble(report.PBBudgetedAmt4);
            double pbtotalbudg5 = Convert.ToDouble(report.PBBudgetedAmt5);
            double pbtotalbudg6 = Convert.ToDouble(report.PBBudgetedAmt6);
            double pbtotalbudg7 = Convert.ToDouble(report.PBBudgetedAmt7);

            projRas.amtSpentPB = pbactex1 + pbactex2 + pbactex3 + pbactex4 + pbactex5 + pbactex6 + pbactex7;
            projRas.totalBudgetPB = Cumbud7v;
            projRas.amtRemaining = projRas.totalBudgetPB - projRas.amtSpentPB;

            projRas.amtSpentP = Convert.ToString(projRas.amtSpentPB);
            projRas.totalBudgetP = Convert.ToString(projRas.totalBudgetPB);
            projRas.amtRemainP = Convert.ToString(projRas.amtRemaining);

            double xzz, zzx, zyz;
            xzz = 30;
            zzx = 22;
            zyz = 77;

            var chartData = new ChartData();

            //********************************************************************************************************************
            // CALCULATING BAR CHART VALUES, NOTE THAT SINCE WE CHANGED FROM THE 0-100% STACKED CHART TO REGULAR CHART, THE VALUES
            // MUST BE LITERAL PERCENTAGES, SO WE DIVIDE THE DOUBLE VALUES BY 100.  PREVIOUSLY WE WENT THE VALUES OUT, BUT THEY
            // REPRESENTED THE PERCENTAGE.    10/12/2016 BR
            //
            //********************************************************************************************************************

            if (fundused > 99 || presltsum > 99 | plotTimeElapsed > 99)
            {

                chartData = new ChartData
                {

                    SeriesNames = new[] {
                        ". ",
                        ". "
                    },
                    CategoryNames = new[] {
                       "Money Spent",
                        "Estimate of Work \nAccomplished",
                         "Time Elapsed"
                    },
                    Values = new double[][] {
                        new double[] {
                          (fundused ), (presltsum ), (plotTimeElapsed )
                           //  (fundused / 100), (presltsum/ 100), (plotTimeElapsed/ 100)
                        },
                        new double[] {
                       fundused > 99? 0: ((100- fundused) ),  presltsum>99? 0:((100-presltsum) ), plotTimeElapsed> 99? 0:((100- plotTimeElapsed) )
                         //    fundused > 99? 0: ((100- fundused)/ 100),  presltsum>99? 0:((100-presltsum)/ 100), plotTimeElapsed> 99? 0:((100- plotTimeElapsed)/ 100)
                        },
                  },
                };
            }
            else
            {
                chartData = new ChartData
                {

                    SeriesNames = new[] {
                        ". ",
                        ". "
                    },
                    CategoryNames = new[] {
                       "Money Spent",
                        "Estimate of Work \nAccomplished",
                         "Time Elapsed"
                    },
                    Values = new double[][] {
                        new double[] {
                           (fundused ), (presltsum ), (plotTimeElapsed )
                           //(fundused/ 100), (presltsum/ 100), (plotTimeElapsed/ 100)
                        },
                        new double[] {
                        ((100- fundused) ),((100-presltsum) ),((100- plotTimeElapsed) )          // 100- fundused,100-presltsum,100- plotTimeElapsed
                        // ((100- fundused)/ 100),((100-presltsum)/100),((100- plotTimeElapsed)/ 100)          // 100- fundused,100-presltsum,100- plotTimeElapsed
                        },
                  },
                };
            }

            byte[] byteArray = template;
            // byte[] byteArray = System.IO.File.ReadAllBytes(fileName);  //used for local testing, disable above
            using (MemoryStream mem = new MemoryStream())
            {
                mem.Write(byteArray, 0, (int)byteArray.Length);
                using (WordprocessingDocument wordDoc =
                    WordprocessingDocument.Open(mem, true))
                {
                    //start of the chart processing

                    MainDocumentPart mainDoc = wordDoc.MainDocumentPart;
                    Body bodyDoc = mainDoc.Document.Body;

                    //////////////////////////////////////
                    foreach (DocumentFormat.OpenXml.OpenXmlElement xde in bodyDoc)
                    {

                        if (xde.InnerText == "Status of Project Milestones ")
                        {
                            xde.InsertAfterSelf(GenerateTable9());
                            // xde.InsertAfterSelf(new Break());
                        }
                        //richTextBox1.Text += "par = " + xde.InnerText.ToString() + "\n";  //used to generate test
                        if (xde.InnerText == " insert_proj_tabl")
                        {
                            // xde.InsertAfterSelf(new Break());
                            xde.InsertAfterSelf(GenerateProjTable());
                        }
                        if (xde.InnerText == "@insert_finan_tabl")    //Project Financial Status")
                        {
                            // xde.InsertAfterSelf(new Break());
                            // xde.InsertAfterSelf(GenerateTable2());
                            xde.InsertAfterSelf(GenerateTableFeb24());
                        }
                        if (xde.InnerText == "@insert_billed_thisqtr")
                        {
                            xde.InsertAfterSelf(new Break());
                            xde.InsertAfterSelf(GenerateTable3());

                            //   xde.InsertAfterSelf(GenerateBarGraph1());
                        }
                    }
                    //  Paragraph[] paragraphs = new Paragraph[4];
                    foreach (var cc515 in wordDoc.ContentControls())
                    {
                        //****************************************************************
                        // we still use content controls for some of the data in the title
                        // and in the extra filled in fields.  They get processed by the static
                        // methods at the start of the class.
                        //****************************************************************
                        #region foreach sdt and xde
                        SdtProperties props = cc515.Elements<SdtProperties>().FirstOrDefault();
                        //  SdtBlock sd = props.Elements<SdtBlock>().First();
                        if (props == null)
                        {
                            // continue;
                        }
                        Tag tag = props.Elements<Tag>().FirstOrDefault();

                        if (tag == null)
                        {
                            continue;
                        }
                        dat1 = tag.Val.ToString();
                        switch (dat1)
                        {
                            case "finalreport":


                                if (report.FinalReportFlag == "Yes")
                                {
                                    cc515.Descendants<Text>().First().Text = "Final Report";
                                }
                                else
                                    cc515.Descendants<Text>().First().Text = "";
                                break;




                            case "ProjNum":
                                if (report.ProjNumber != null)
                                {
                                    cc515.Descendants<Text>().First().Text = ProjNumber; // report.ProjNumber;
                                }
                                break;
                            case "ExplFor":
                                if (reportA.ExplforTasksBehindSch != null)
                                {
                                    cc515.Descendants<Text>().First().Text = explfortasksbehind; // ! reportA.ExplforTasksBehindSch;
                                }
                                break;
                            case "PIName":
                                cc515.Descendants<Text>().First().Text = NamePI; // report.NamePI;
                                break;
                            case "SacChair":
                                cc515.Descendants<Text>().First().Text = NameSACchair; // report.NameSACchair;
                                break;
                            case "kyspr":
                                cc515.Descendants<Text>().First().Text = projectType;
                                break;

                            case "QtrEnd":  // hard code this field per Joe C.
                                cc515.Descendants<Text>().First().Text = quarterending; // report.QtrEnding;
                                break;

                            case "proj_status":
                                cc515.Descendants<Text>().First().Text = CurrentStatus;
                                break;

                            case "projentity":
                                cc515.Descendants<Text>().First().Text = ProjEntity;
                                break;

                            case "actualcompdt":
                                cc515.Descendants<Text>().First().Text = ActualEndDate;
                                break;

                                //cc.Descendants<Text>().First().Text = "June 30, 2015"; //reportA.QtrEnding;
                            case "problemsenc":
                                cc515.Descendants<Text>().First().Text = explfortasksbehind;
                                break;
                            case "WorkAccomplished":
                                cc515.Descendants<Text>().First().Text = workaccomplished;
                                //if (reportA.WorkAccomplishedandProblsEnc != null)
                                //{
                                //    cc.Descendants<Text>().First().Text = workaccomplished; // reportA.WorkAccomplishedandProblsEnc;
                                //}
                                break;
                            case "ProjName":
                                if (report.ProjName != null)
                                {
                                    cc515.Descendants<Text>().First().Text = ProjName; // report.ProjName;
                                }
                                break;

                            case "BeginDate":
                                if (report.StartDate != null) { cc515.Descendants<Text>().First().Text = StartDate; }
                                break;

                            case "EndDate":
                                if (report.SchEndDate != null) { cc515.Descendants<Text>().First().Text = SchEndDate; }
                                break;

                            default:
                                break;
                        }
                        #endregion

                    }


                    var mdXDoc = mainDoc.GetXDocument();
                    var cc2 = mdXDoc.Descendants(W.sdt)
        .FirstOrDefault(sdt => (string)sdt.Elements(W.sdtPr).Elements(W.tag).Attributes(W.val).First() == "Chart1");
                    if (cc2 != null)
                    {
                        var chartRid = "rId5";// (string)cc.Descendants(C.chart).Attributes(R.id).FirstOrDefault();
                        if (chartRid != null)
                        {
                            ChartPart chartPart = (ChartPart)mainDoc.GetPartById(chartRid);



                            int setAxis = 0;

                            // chartPart.ChartStyleParts.First().RootElement.val = System.Drawing.Color.Blue;
                            UpdateChart(chartPart, chartData);
                            //(fundused/ 100), (presltsum ), (plotTimeElapsed )
                            if (fundused < 101 && presltsum < 101 && plotTimeElapsed < 101)
                            {
                                setAxis = 100;
                                ChangeChartPart(chartPart, setAxis);

                            }
                            else
                            {
                                ChangeChartPart(chartPart, 0);
                            }




                            var newContent = cc2.Elements(W.sdtContent).Elements().Select(e => new XElement(e));
                            // cc.AddAfterSelf(newContent)
                            cc2.ReplaceWith(newContent);
                            mainDoc.PutXDocument();
                        }
                    }


                    mainDoc.Document.Save();
                }
                memStream = mem.ToArray();
                
                
                //Response.Flush();
                
            }
            return memStream;
        }

        public Table GenerateProjTable()

        {
            //This generates the Status of Project Tasks which is the first printout on the report.

            //DateTime tqtrend = new DateTime();
            //tqtrend = Convert.ToDateTime(quarterending);  original
            DateTime tqtrend = new DateTime();
            // tqtrend = Convert.ToDateTime(quarterending);
            if (DateTime.TryParse(quarterending, out tqtrend)) { }


            Paragraph paragraph1 = new Paragraph() { RsidParagraphMarkRevision = "00547B06", RsidParagraphAddition = "00D8122F", RsidParagraphProperties = "00DA2717", RsidRunAdditionDefault = "00D8122F" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId1 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification1 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties1 = new ParagraphMarkRunProperties();
            FontSize fontSize1 = new FontSize() { Val = "8" };
            FontSizeComplexScript fontSizeComplexScript1 = new FontSizeComplexScript() { Val = "8" };

            paragraphMarkRunProperties1.Append(fontSize1);
            paragraphMarkRunProperties1.Append(fontSizeComplexScript1);

            paragraphProperties1.Append(paragraphStyleId1);
            paragraphProperties1.Append(justification1);
            paragraphProperties1.Append(paragraphMarkRunProperties1);

            paragraph1.Append(paragraphProperties1);

            Table table1 = new Table();

            TableProperties tableProperties1 = new TableProperties();
            TableStyle tableStyle1 = new TableStyle() { Val = "TableGrid" };
            TableWidth tableWidth1 = new TableWidth() { Width = "10800", Type = TableWidthUnitValues.Dxa };
            TableIndentation tableIndentation1 = new TableIndentation() { Width = 85, Type = TableWidthUnitValues.Dxa };
            TableLook tableLook1 = new TableLook() { Val = "04A0", FirstRow = true, LastRow = false, FirstColumn = true, LastColumn = false, NoHorizontalBand = false, NoVerticalBand = true };

            tableProperties1.Append(tableStyle1);
            tableProperties1.Append(tableWidth1);
            tableProperties1.Append(tableIndentation1);
            tableProperties1.Append(tableLook1);

            TableGrid tableGrid1 = new TableGrid();
            GridColumn gridColumn1 = new GridColumn() { Width = "6570" };
            GridColumn gridColumn2 = new GridColumn() { Width = "1260" };
            // GridColumn gridColumn3 = new GridColumn() { Width = "1980" };
            GridColumn gridColumn4 = new GridColumn() { Width = "1530" };
            GridColumn gridColumn5 = new GridColumn() { Width = "1440" };

            tableGrid1.Append(gridColumn1);
            tableGrid1.Append(gridColumn2);
            // tableGrid1.Append(gridColumn3);
            tableGrid1.Append(gridColumn4);
            tableGrid1.Append(gridColumn5);

            TableRow tableRow1 = new TableRow() { RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell1 = new TableCell();

            TableCellProperties tableCellProperties1 = new TableCellProperties();
            TableCellWidth tableCellWidth1 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties1.Append(tableCellWidth1);

            Paragraph paragraph2 = new Paragraph() { RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "000B7D63", RsidRunAdditionDefault = "00EA2820" };

            ParagraphProperties paragraphProperties2 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId2 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification2 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties2 = new ParagraphMarkRunProperties();
            FontSize fontSize2 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript2 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties2.Append(fontSize2);
            paragraphMarkRunProperties2.Append(fontSizeComplexScript2);

            paragraphProperties2.Append(paragraphStyleId2);
            paragraphProperties2.Append(justification2);
            paragraphProperties2.Append(paragraphMarkRunProperties2);

            Run run1 = new Run();

            RunProperties runProperties1 = new RunProperties();
            FontSize fontSize3 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript3 = new FontSizeComplexScript() { Val = "28" };

            runProperties1.Append(fontSize3);
            runProperties1.Append(fontSizeComplexScript3);
            Text text1 = new Text();
            text1.Text = "Task";

            run1.Append(runProperties1);
            run1.Append(text1);

            paragraph2.Append(paragraphProperties2);
            paragraph2.Append(run1);

            tableCell1.Append(tableCellProperties1);
            tableCell1.Append(paragraph2);

            TableCell tableCell2 = new TableCell();

            TableCellProperties tableCellProperties2 = new TableCellProperties();
            TableCellWidth tableCellWidth2 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties2.Append(tableCellWidth2);

            Paragraph paragraph3 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "000B7D63", RsidRunAdditionDefault = "00EA2820" };

            ParagraphProperties paragraphProperties3 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId3 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification3 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties3 = new ParagraphMarkRunProperties();
            FontSize fontSize4 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript4 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties3.Append(fontSize4);
            paragraphMarkRunProperties3.Append(fontSizeComplexScript4);

            paragraphProperties3.Append(paragraphStyleId3);
            paragraphProperties3.Append(justification3);
            paragraphProperties3.Append(paragraphMarkRunProperties3);

            Run run2 = new Run() { RsidRunProperties = "0038304B" };

            RunProperties runProperties2 = new RunProperties();
            FontSize fontSize5 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript5 = new FontSizeComplexScript() { Val = "28" };

            runProperties2.Append(fontSize5);
            runProperties2.Append(fontSizeComplexScript5);
            Text text2 = new Text();
            text2.Text = "% Complete";

            run2.Append(runProperties2);
            run2.Append(text2);

            paragraph3.Append(paragraphProperties3);
            paragraph3.Append(run2);

            tableCell2.Append(tableCellProperties2);
            tableCell2.Append(paragraph3);

            //TableCell tableCell3 = new TableCell();

            //TableCellProperties tableCellProperties3 = new TableCellProperties();
            //TableCellWidth tableCellWidth3 = new TableCellWidth() { Width = "1980", Type = TableWidthUnitValues.Dxa };

            //tableCellProperties3.Append(tableCellWidth3);

            //Paragraph paragraph4 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "00EA2820" };

            //ParagraphProperties paragraphProperties4 = new ParagraphProperties();
            //ParagraphStyleId paragraphStyleId4 = new ParagraphStyleId() { Val = "NoSpacing" };
            //Justification justification4 = new Justification() { Val = JustificationValues.Center };

            //ParagraphMarkRunProperties paragraphMarkRunProperties4 = new ParagraphMarkRunProperties();
            //FontSize fontSize6 = new FontSize() { Val = "28" };
            //FontSizeComplexScript fontSizeComplexScript6 = new FontSizeComplexScript() { Val = "28" };

            //paragraphMarkRunProperties4.Append(fontSize6);
            //paragraphMarkRunProperties4.Append(fontSizeComplexScript6);

            //paragraphProperties4.Append(paragraphStyleId4);
            //paragraphProperties4.Append(justification4);
            //paragraphProperties4.Append(paragraphMarkRunProperties4);

            //Run run3 = new Run() { RsidRunProperties = "0038304B" };

            //RunProperties runProperties3 = new RunProperties();
            //FontSize fontSize7 = new FontSize() { Val = "28" };
            //FontSizeComplexScript fontSizeComplexScript7 = new FontSizeComplexScript() { Val = "28" };

            //runProperties3.Append(fontSize7);
            //runProperties3.Append(fontSizeComplexScript7);
            //Text text3 = new Text();
            //text3.Text = "Status";

            //run3.Append(runProperties3);
            //run3.Append(text3);

            //paragraph4.Append(paragraphProperties4);
            //paragraph4.Append(run3);

            //tableCell3.Append(tableCellProperties3);
            //tableCell3.Append(paragraph4);

            TableCell tableCell4 = new TableCell();

            TableCellProperties tableCellProperties4 = new TableCellProperties();
            TableCellWidth tableCellWidth4 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties4.Append(tableCellWidth4);

            Paragraph paragraph5 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "00EA2820" };

            ParagraphProperties paragraphProperties5 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId5 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification5 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties5 = new ParagraphMarkRunProperties();
            FontSize fontSize8 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript8 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties5.Append(fontSize8);
            paragraphMarkRunProperties5.Append(fontSizeComplexScript8);

            paragraphProperties5.Append(paragraphStyleId5);
            paragraphProperties5.Append(justification5);
            paragraphProperties5.Append(paragraphMarkRunProperties5);

            Run run4 = new Run() { RsidRunProperties = "0038304B" };

            RunProperties runProperties4 = new RunProperties();
            FontSize fontSize9 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript9 = new FontSizeComplexScript() { Val = "28" };

            runProperties4.Append(fontSize9);
            runProperties4.Append(fontSizeComplexScript9);
            Text text4 = new Text() { Space = SpaceProcessingModeValues.Preserve };
            text4.Text = "Planned ";

            run4.Append(runProperties4);
            run4.Append(text4);

            Run run5 = new Run() { RsidRunProperties = "0038304B", RsidRunAddition = "00CA4394" };

            RunProperties runProperties5 = new RunProperties();
            FontSize fontSize10 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript10 = new FontSizeComplexScript() { Val = "28" };

            runProperties5.Append(fontSize10);
            runProperties5.Append(fontSizeComplexScript10);
            Text text5 = new Text() { Space = SpaceProcessingModeValues.Preserve };
            text5.Text = "                                          ";

            run5.Append(runProperties5);
            run5.Append(text5);

            Run run6 = new Run() { RsidRunProperties = "0038304B" };

            RunProperties runProperties6 = new RunProperties();
            FontSize fontSize11 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript11 = new FontSizeComplexScript() { Val = "28" };

            runProperties6.Append(fontSize11);
            runProperties6.Append(fontSizeComplexScript11);
            Text text6 = new Text();
            text6.Text = "Date";

            run6.Append(runProperties6);
            run6.Append(text6);

            paragraph5.Append(paragraphProperties5);
            paragraph5.Append(run4);
            paragraph5.Append(run5);
            paragraph5.Append(run6);

            tableCell4.Append(tableCellProperties4);
            tableCell4.Append(paragraph5);

            TableCell tableCell5 = new TableCell();

            TableCellProperties tableCellProperties5 = new TableCellProperties();
            TableCellWidth tableCellWidth5 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties5.Append(tableCellWidth5);

            Paragraph paragraph6 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "00EA2820" };

            ParagraphProperties paragraphProperties6 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId6 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification6 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties6 = new ParagraphMarkRunProperties();
            FontSize fontSize12 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript12 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties6.Append(fontSize12);
            paragraphMarkRunProperties6.Append(fontSizeComplexScript12);

            paragraphProperties6.Append(paragraphStyleId6);
            paragraphProperties6.Append(justification6);
            paragraphProperties6.Append(paragraphMarkRunProperties6);

            Run run7 = new Run() { RsidRunProperties = "0038304B" };

            RunProperties runProperties7 = new RunProperties();
            FontSize fontSize13 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript13 = new FontSizeComplexScript() { Val = "28" };

            runProperties7.Append(fontSize13);
            runProperties7.Append(fontSizeComplexScript13);
            Text text7 = new Text();
            text7.Text = "Actual Date";

            run7.Append(runProperties7);
            run7.Append(text7);

            paragraph6.Append(paragraphProperties6);
            paragraph6.Append(run7);

            tableCell5.Append(tableCellProperties5);
            tableCell5.Append(paragraph6);

            tableRow1.Append(tableCell1);
            tableRow1.Append(tableCell2);
            // tableRow1.Append(tableCell3);  take out the Status column
            tableRow1.Append(tableCell4);
            tableRow1.Append(tableCell5);

            TableRow tableRow2 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell6 = new TableCell();

            TableCellProperties tableCellProperties6 = new TableCellProperties();
            TableCellWidth tableCellWidth6 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties6.Append(tableCellWidth6);

            Paragraph paragraph7 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "005B2E62", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties7 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId7 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties7 = new ParagraphMarkRunProperties();
            Bold bold1 = new Bold() { Val = false };
            FontSize fontSize14 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript14 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties7.Append(bold1);
            paragraphMarkRunProperties7.Append(fontSize14);
            paragraphMarkRunProperties7.Append(fontSizeComplexScript14);

            paragraphProperties7.Append(paragraphStyleId7);
            paragraphProperties7.Append(paragraphMarkRunProperties7);

            Run run8 = new Run();

            RunProperties runProperties8 = new RunProperties();
            Bold bold2 = new Bold() { Val = false };
            FontSize fontSize15 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript15 = new FontSizeComplexScript() { Val = "24" };

            runProperties8.Append(bold2);
            runProperties8.Append(fontSize15);
            runProperties8.Append(fontSizeComplexScript15);
            Text text8 = new Text();
            text8.Text = "Task 1: " + PTBTaskName1;

            run8.Append(runProperties8);
            run8.Append(text8);

            paragraph7.Append(paragraphProperties7);
            paragraph7.Append(run8);

            tableCell6.Append(tableCellProperties6);
            tableCell6.Append(paragraph7);

            TableCell tableCell7 = new TableCell();

            TableCellProperties tableCellProperties7 = new TableCellProperties();
            TableCellWidth tableCellWidth7 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties7.Append(tableCellWidth7);

            Paragraph paragraph8 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00C90A0D", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties8 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId8 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties8 = new ParagraphMarkRunProperties();
            Bold bold3 = new Bold() { Val = false };
            FontSize fontSize16 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript16 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties8.Append(bold3);
            paragraphMarkRunProperties8.Append(fontSize16);
            paragraphMarkRunProperties8.Append(fontSizeComplexScript16);

            paragraphProperties8.Append(paragraphStyleId8);
            paragraphProperties8.Append(paragraphMarkRunProperties8);

            Run run9 = new Run();

            RunProperties runProperties9 = new RunProperties();
            Bold bold4 = new Bold() { Val = false };
            FontSize fontSize17 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript17 = new FontSizeComplexScript() { Val = "24" };

            runProperties9.Append(bold4);
            runProperties9.Append(fontSize17);
            runProperties9.Append(fontSizeComplexScript17);
            Text text9 = new Text();
            text9.Text = PTBPercentComplete1 + " %";//"P1";

            run9.Append(runProperties9);
            run9.Append(text9);

            paragraph8.Append(paragraphProperties8);
            paragraph8.Append(run9);

            tableCell7.Append(tableCellProperties7);
            tableCell7.Append(paragraph8);



            TableCell tableCell9 = new TableCell();

            TableCellProperties tableCellProperties9 = new TableCellProperties();
            TableCellWidth tableCellWidth9 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties9.Append(tableCellWidth9);

            Paragraph paragraph10 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties10 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId10 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification8 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties10 = new ParagraphMarkRunProperties();
            Bold bold7 = new Bold() { Val = false };
            FontSize fontSize20 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript20 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties10.Append(bold7);
            paragraphMarkRunProperties10.Append(fontSize20);
            paragraphMarkRunProperties10.Append(fontSizeComplexScript20);

            paragraphProperties10.Append(paragraphStyleId10);
            paragraphProperties10.Append(justification8);
            paragraphProperties10.Append(paragraphMarkRunProperties10);

            Run run11 = new Run();

            RunProperties runProperties11 = new RunProperties();
            Bold bold8 = new Bold() { Val = false };
            FontSize fontSize21 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript21 = new FontSizeComplexScript() { Val = "24" };

            runProperties11.Append(bold8);
            runProperties11.Append(fontSize21);
            runProperties11.Append(fontSizeComplexScript21);
            Text text11 = new Text();
            text11.Text = task1startdate; //"Pd1";

            run11.Append(runProperties11);
            run11.Append(text11);

            paragraph10.Append(paragraphProperties10);
            paragraph10.Append(run11);

            tableCell9.Append(tableCellProperties9);
            tableCell9.Append(paragraph10);

            TableCell tableCell10 = new TableCell();

            TableCellProperties tableCellProperties10 = new TableCellProperties();
            TableCellWidth tableCellWidth10 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties10.Append(tableCellWidth10);

            Paragraph paragraph11 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties11 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId11 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification9 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties11 = new ParagraphMarkRunProperties();
            Bold bold9 = new Bold() { Val = false };
            FontSize fontSize22 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript22 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties11.Append(bold9);
            paragraphMarkRunProperties11.Append(fontSize22);
            paragraphMarkRunProperties11.Append(fontSizeComplexScript22);

            paragraphProperties11.Append(paragraphStyleId11);
            paragraphProperties11.Append(justification9);
            paragraphProperties11.Append(paragraphMarkRunProperties11);

            Run run12 = new Run();

            RunProperties runProperties12 = new RunProperties();
            Bold bold10 = new Bold() { Val = false };
            //Color color1 = new Color() { Val = TaskisLate1 }; //PDlate1 };
            FontSize fontSize23 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript23 = new FontSizeComplexScript() { Val = "24" };

            runProperties12.Append(bold10);
            //runProperties12.Append(color1);
            runProperties12.Append(fontSize23);
            runProperties12.Append(fontSizeComplexScript23);
            Text text12 = new Text();
            DateTime date1start = new DateTime();        //, date1act;
            DateTime date1act = new DateTime();
            Text ActualDate1 = new Text();
            if (task1actualdate != null && task1actualdate.Length >= 6)
            {
                date1act = Convert.ToDateTime(task1actualdate);

            }
            else { date1act = tqtrend; ActualDate1.Text = task1actualdate; }
            if (task1startdate != null && task1startdate.Length >= 6)
            {
                date1start = Convert.ToDateTime(task1startdate);

            }
            else { date1start = tqtrend; }

            if (!PTBPercentComplete1.Contains("100"))
            {

                int res1 = DateTime.Compare(tqtrend, date1start);
                //int res1 = DateTime.Compare(date1act, date1start);

                if (PTBBehindSchedule1.Contains("Yes"))
                {
                    ActualDate1.Text = "Behind*"; TaskisLate1 = "Black";
                }
                else
                {
                    if (res1 > 0) { ActualDate1.Text = "Behind*"; TaskisLate1 = "Black"; }
                    if (res1 < 0) { ActualDate1.Text = task1actualdate; TaskisLate1 = "Black"; }
                }
            }
            else { ActualDate1.Text = task1actualdate; }
            Color color1 = new Color() { Val = TaskisLate1 }; //PDlate1 };
            runProperties12.Append(color1);
            //text12.Text = ActualDate1.ToString();
            text12 = ActualDate1;



            //task1actualdate; //"Ad1";

            run12.Append(runProperties12);
            run12.Append(text12);

            paragraph11.Append(paragraphProperties11);
            paragraph11.Append(run12);

            tableCell10.Append(tableCellProperties10);
            tableCell10.Append(paragraph11);

            tableRow2.Append(tableCell6);
            tableRow2.Append(tableCell7);
            // tableRow2.Append(tableCell8);
            tableRow2.Append(tableCell9);
            tableRow2.Append(tableCell10);

            TableRow tableRow3 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell11 = new TableCell();

            TableCellProperties tableCellProperties11 = new TableCellProperties();
            TableCellWidth tableCellWidth11 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties11.Append(tableCellWidth11);

            Paragraph paragraph12 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties12 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId12 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties12 = new ParagraphMarkRunProperties();
            Bold bold11 = new Bold() { Val = false };
            FontSize fontSize24 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript24 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties12.Append(bold11);
            paragraphMarkRunProperties12.Append(fontSize24);
            paragraphMarkRunProperties12.Append(fontSizeComplexScript24);

            paragraphProperties12.Append(paragraphStyleId12);
            paragraphProperties12.Append(paragraphMarkRunProperties12);

            Run run13 = new Run();

            RunProperties runProperties13 = new RunProperties();
            Bold bold12 = new Bold() { Val = false };
            FontSize fontSize25 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript25 = new FontSizeComplexScript() { Val = "24" };

            runProperties13.Append(bold12);
            runProperties13.Append(fontSize25);
            runProperties13.Append(fontSizeComplexScript25);
            Text text13 = new Text();
            text13.Text = "Task 2: " + PTBTaskName2;

            run13.Append(runProperties13);
            run13.Append(text13);

            paragraph12.Append(paragraphProperties12);
            paragraph12.Append(run13);

            tableCell11.Append(tableCellProperties11);
            tableCell11.Append(paragraph12);

            TableCell tableCell12 = new TableCell();

            TableCellProperties tableCellProperties12 = new TableCellProperties();
            TableCellWidth tableCellWidth12 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties12.Append(tableCellWidth12);

            Paragraph paragraph13 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties13 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId13 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties13 = new ParagraphMarkRunProperties();
            Bold bold13 = new Bold() { Val = false };
            FontSize fontSize26 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript26 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties13.Append(bold13);
            paragraphMarkRunProperties13.Append(fontSize26);
            paragraphMarkRunProperties13.Append(fontSizeComplexScript26);

            paragraphProperties13.Append(paragraphStyleId13);
            paragraphProperties13.Append(paragraphMarkRunProperties13);

            Run run14 = new Run();

            RunProperties runProperties14 = new RunProperties();
            Bold bold14 = new Bold() { Val = false };
            FontSize fontSize27 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript27 = new FontSizeComplexScript() { Val = "24" };

            runProperties14.Append(bold14);
            runProperties14.Append(fontSize27);
            runProperties14.Append(fontSizeComplexScript27);
            Text text14 = new Text();
            text14.Text = PTBPercentComplete2 + " %";//"P2";

            run14.Append(runProperties14);
            run14.Append(text14);

            paragraph13.Append(paragraphProperties13);
            paragraph13.Append(run14);

            tableCell12.Append(tableCellProperties12);
            tableCell12.Append(paragraph13);





            //ParagraphProperties paragraphProperties14 = new ParagraphProperties();
            //ParagraphStyleId paragraphStyleId14 = new ParagraphStyleId() { Val = "NoSpacing" };
            //Justification justification10 = new Justification() { Val = JustificationValues.Center };

            //ParagraphMarkRunProperties paragraphMarkRunProperties14 = new ParagraphMarkRunProperties();
            //Bold bold15 = new Bold() { Val = false };
            //FontSize fontSize28 = new FontSize() { Val = "24" };
            //FontSizeComplexScript fontSizeComplexScript28 = new FontSizeComplexScript() { Val = "24" };

            //paragraphMarkRunProperties14.Append(bold15);
            //paragraphMarkRunProperties14.Append(fontSize28);
            //paragraphMarkRunProperties14.Append(fontSizeComplexScript28);

            //paragraphProperties14.Append(paragraphStyleId14);
            //paragraphProperties14.Append(justification10);
            //paragraphProperties14.Append(paragraphMarkRunProperties14);

            //Run run15 = new Run();

            //RunProperties runProperties15 = new RunProperties();
            //Bold bold16 = new Bold() { Val = false };
            //FontSize fontSize29 = new FontSize() { Val = "24" };
            //FontSizeComplexScript fontSizeComplexScript29 = new FontSizeComplexScript() { Val = "24" };

            //runProperties15.Append(bold16);
            //runProperties15.Append(fontSize29);
            //runProperties15.Append(fontSizeComplexScript29);
            //Text text15 = new Text();
            //text15.Text = status2; //"S2";

            //run15.Append(runProperties15);
            //run15.Append(text15);

            //paragraph14.Append(paragraphProperties14);
            //paragraph14.Append(run15);

            //tableCell13.Append(tableCellProperties13);
            //tableCell13.Append(paragraph14);

            TableCell tableCell14 = new TableCell();

            TableCellProperties tableCellProperties14 = new TableCellProperties();
            TableCellWidth tableCellWidth14 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties14.Append(tableCellWidth14);

            Paragraph paragraph15 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties15 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId15 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification11 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties15 = new ParagraphMarkRunProperties();
            Bold bold17 = new Bold() { Val = false };
            FontSize fontSize30 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript30 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties15.Append(bold17);
            paragraphMarkRunProperties15.Append(fontSize30);
            paragraphMarkRunProperties15.Append(fontSizeComplexScript30);

            paragraphProperties15.Append(paragraphStyleId15);
            paragraphProperties15.Append(justification11);
            paragraphProperties15.Append(paragraphMarkRunProperties15);

            Run run16 = new Run();

            RunProperties runProperties16 = new RunProperties();
            Bold bold18 = new Bold() { Val = false };
            FontSize fontSize31 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript31 = new FontSizeComplexScript() { Val = "24" };

            runProperties16.Append(bold18);
            runProperties16.Append(fontSize31);
            runProperties16.Append(fontSizeComplexScript31);
            Text text16 = new Text();
            text16.Text = task2startdate; //"Pd2";

            run16.Append(runProperties16);
            run16.Append(text16);

            paragraph15.Append(paragraphProperties15);
            paragraph15.Append(run16);

            tableCell14.Append(tableCellProperties14);
            tableCell14.Append(paragraph15);

            TableCell tableCell15 = new TableCell();

            TableCellProperties tableCellProperties15 = new TableCellProperties();
            TableCellWidth tableCellWidth15 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties15.Append(tableCellWidth15);

            Paragraph paragraph16 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties16 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId16 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification12 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties16 = new ParagraphMarkRunProperties();
            Bold bold19 = new Bold() { Val = false };
            FontSize fontSize32 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript32 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties16.Append(bold19);
            paragraphMarkRunProperties16.Append(fontSize32);
            paragraphMarkRunProperties16.Append(fontSizeComplexScript32);

            paragraphProperties16.Append(paragraphStyleId16);
            paragraphProperties16.Append(justification12);
            paragraphProperties16.Append(paragraphMarkRunProperties16);

            Run run17 = new Run();

            RunProperties runProperties17 = new RunProperties();
            Bold bold20 = new Bold() { Val = false };
            // Color color2 = new Color() { Val = TaskisLate2 }; // PDlate2 };
            FontSize fontSize33 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript33 = new FontSizeComplexScript() { Val = "24" };

            runProperties17.Append(bold20);

            runProperties17.Append(fontSize33);
            runProperties17.Append(fontSizeComplexScript33);
            Text text17 = new Text();





            DateTime date2start = new DateTime();        //, date1act;
            DateTime date2act = new DateTime();
            Text ActualDate2 = new Text();
            if (task2actualdate != null && task2actualdate.Length >= 6)
            {
                date2act = Convert.ToDateTime(task2actualdate);

            }
            else { date2act = tqtrend; ActualDate2.Text = task2actualdate; }
            if (task2startdate != null && task2startdate.Length >= 6)
            {
                date2start = Convert.ToDateTime(task2startdate);

            }
            else { date2start = tqtrend; }

            if (!PTBPercentComplete2.Contains("100"))
            {

                int res2 = DateTime.Compare(tqtrend, date2start);
                if (PTBBehindSchedule2.Contains("Yes"))
                {
                    ActualDate2.Text = "Behind*"; TaskisLate2 = "Black";
                }
                else
                {
                    if (res2 > 0) { ActualDate2.Text = "Behind*"; TaskisLate2 = "Black"; }
                    if (res2 < 0) { ActualDate2.Text = task2actualdate; TaskisLate2 = "Black"; }
                }
            }
            else { ActualDate2.Text = task2actualdate; }
            Color color2 = new Color() { Val = TaskisLate2 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties17.Append(color2);
            text17 = ActualDate2;
            // text12 = ActualDate1;








            // text17.Text = task2actualdate; //"Ad2";

            run17.Append(runProperties17);
            run17.Append(text17);

            paragraph16.Append(paragraphProperties16);
            paragraph16.Append(run17);

            tableCell15.Append(tableCellProperties15);
            tableCell15.Append(paragraph16);

            tableRow3.Append(tableCell11);
            tableRow3.Append(tableCell12);
            // tableRow3.Append(tableCell13);
            tableRow3.Append(tableCell14);
            tableRow3.Append(tableCell15);

            TableRow tableRow4 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell16 = new TableCell();

            TableCellProperties tableCellProperties16 = new TableCellProperties();
            TableCellWidth tableCellWidth16 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties16.Append(tableCellWidth16);

            Paragraph paragraph17 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties17 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId17 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties17 = new ParagraphMarkRunProperties();
            Bold bold21 = new Bold() { Val = false };
            FontSize fontSize34 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript34 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties17.Append(bold21);
            paragraphMarkRunProperties17.Append(fontSize34);
            paragraphMarkRunProperties17.Append(fontSizeComplexScript34);

            paragraphProperties17.Append(paragraphStyleId17);
            paragraphProperties17.Append(paragraphMarkRunProperties17);

            Run run18 = new Run();

            RunProperties runProperties18 = new RunProperties();
            Bold bold22 = new Bold() { Val = false };
            FontSize fontSize35 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript35 = new FontSizeComplexScript() { Val = "24" };

            runProperties18.Append(bold22);
            runProperties18.Append(fontSize35);
            runProperties18.Append(fontSizeComplexScript35);
            Text text18 = new Text();
            text18.Text = "Task 3: " + PTBTaskName3;

            run18.Append(runProperties18);
            run18.Append(text18);

            paragraph17.Append(paragraphProperties17);
            paragraph17.Append(run18);

            tableCell16.Append(tableCellProperties16);
            tableCell16.Append(paragraph17);

            TableCell tableCell17 = new TableCell();

            TableCellProperties tableCellProperties17 = new TableCellProperties();
            TableCellWidth tableCellWidth17 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties17.Append(tableCellWidth17);

            Paragraph paragraph18 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties18 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId18 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties18 = new ParagraphMarkRunProperties();
            Bold bold23 = new Bold() { Val = false };
            FontSize fontSize36 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript36 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties18.Append(bold23);
            paragraphMarkRunProperties18.Append(fontSize36);
            paragraphMarkRunProperties18.Append(fontSizeComplexScript36);

            paragraphProperties18.Append(paragraphStyleId18);
            paragraphProperties18.Append(paragraphMarkRunProperties18);

            Run run19 = new Run();

            RunProperties runProperties19 = new RunProperties();
            Bold bold24 = new Bold() { Val = false };
            FontSize fontSize37 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript37 = new FontSizeComplexScript() { Val = "24" };

            runProperties19.Append(bold24);
            runProperties19.Append(fontSize37);
            runProperties19.Append(fontSizeComplexScript37);
            Text text19 = new Text();
            text19.Text = PTBPercentComplete3 + " %";//"P3";

            run19.Append(runProperties19);
            run19.Append(text19);

            paragraph18.Append(paragraphProperties18);
            paragraph18.Append(run19);

            tableCell17.Append(tableCellProperties17);
            tableCell17.Append(paragraph18);

            //TableCell tableCell18 = new TableCell();

            //TableCellProperties tableCellProperties18 = new TableCellProperties();
            //TableCellWidth tableCellWidth18 = new TableCellWidth() { Width = "1980", Type = TableWidthUnitValues.Dxa };

            //tableCellProperties18.Append(tableCellWidth18);

            //Paragraph paragraph19 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            //ParagraphProperties paragraphProperties19 = new ParagraphProperties();
            //ParagraphStyleId paragraphStyleId19 = new ParagraphStyleId() { Val = "NoSpacing" };
            //Justification justification13 = new Justification() { Val = JustificationValues.Center };

            //ParagraphMarkRunProperties paragraphMarkRunProperties19 = new ParagraphMarkRunProperties();
            //Bold bold25 = new Bold() { Val = false };
            //FontSize fontSize38 = new FontSize() { Val = "24" };
            //FontSizeComplexScript fontSizeComplexScript38 = new FontSizeComplexScript() { Val = "24" };

            //paragraphMarkRunProperties19.Append(bold25);
            //paragraphMarkRunProperties19.Append(fontSize38);
            //paragraphMarkRunProperties19.Append(fontSizeComplexScript38);

            //paragraphProperties19.Append(paragraphStyleId19);
            //paragraphProperties19.Append(justification13);
            //paragraphProperties19.Append(paragraphMarkRunProperties19);

            //Run run20 = new Run();

            //RunProperties runProperties20 = new RunProperties();
            //Bold bold26 = new Bold() { Val = false };
            //FontSize fontSize39 = new FontSize() { Val = "24" };
            //FontSizeComplexScript fontSizeComplexScript39 = new FontSizeComplexScript() { Val = "24" };

            //runProperties20.Append(bold26);
            //runProperties20.Append(fontSize39);
            //runProperties20.Append(fontSizeComplexScript39);
            //Text text20 = new Text();
            //text20.Text = status3; //"S3";

            //run20.Append(runProperties20);
            //run20.Append(text20);

            //paragraph19.Append(paragraphProperties19);
            //paragraph19.Append(run20);

            //tableCell18.Append(tableCellProperties18);
            //tableCell18.Append(paragraph19);

            TableCell tableCell19 = new TableCell();

            TableCellProperties tableCellProperties19 = new TableCellProperties();
            TableCellWidth tableCellWidth19 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties19.Append(tableCellWidth19);

            Paragraph paragraph20 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties20 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId20 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification14 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties20 = new ParagraphMarkRunProperties();
            Bold bold27 = new Bold() { Val = false };
            FontSize fontSize40 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript40 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties20.Append(bold27);
            paragraphMarkRunProperties20.Append(fontSize40);
            paragraphMarkRunProperties20.Append(fontSizeComplexScript40);

            paragraphProperties20.Append(paragraphStyleId20);
            paragraphProperties20.Append(justification14);
            paragraphProperties20.Append(paragraphMarkRunProperties20);

            Run run21 = new Run();

            RunProperties runProperties21 = new RunProperties();
            Bold bold28 = new Bold() { Val = false };
            FontSize fontSize41 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript41 = new FontSizeComplexScript() { Val = "24" };

            runProperties21.Append(bold28);
            runProperties21.Append(fontSize41);
            runProperties21.Append(fontSizeComplexScript41);
            Text text21 = new Text();
            text21.Text = task3startdate; //"Pd3";

            run21.Append(runProperties21);
            run21.Append(text21);

            paragraph20.Append(paragraphProperties20);
            paragraph20.Append(run21);

            tableCell19.Append(tableCellProperties19);
            tableCell19.Append(paragraph20);

            TableCell tableCell20 = new TableCell();

            TableCellProperties tableCellProperties20 = new TableCellProperties();
            TableCellWidth tableCellWidth20 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties20.Append(tableCellWidth20);

            Paragraph paragraph21 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties21 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId21 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification15 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties21 = new ParagraphMarkRunProperties();
            Bold bold29 = new Bold() { Val = false };
            FontSize fontSize42 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript42 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties21.Append(bold29);
            paragraphMarkRunProperties21.Append(fontSize42);
            paragraphMarkRunProperties21.Append(fontSizeComplexScript42);

            paragraphProperties21.Append(paragraphStyleId21);
            paragraphProperties21.Append(justification15);
            paragraphProperties21.Append(paragraphMarkRunProperties21);

            Run run22 = new Run();

            RunProperties runProperties22 = new RunProperties();
            Bold bold30 = new Bold() { Val = false };
            //     Color color3 = new Color() { Val = TaskisLate3 };
            FontSize fontSize43 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript43 = new FontSizeComplexScript() { Val = "24" };

            runProperties22.Append(bold30);
            // runProperties22.Append(color3);
            runProperties22.Append(fontSize43);
            runProperties22.Append(fontSizeComplexScript43);
            Text text22 = new Text();




            DateTime date3start = new DateTime();        //, date1act;
            DateTime date3act = new DateTime();
            Text ActualDate3 = new Text();
            if (task3actualdate != null && task3actualdate.Length >= 6)
            {
                date3act = Convert.ToDateTime(task3actualdate);

            }
            else { date3act = tqtrend; ActualDate3.Text = task3actualdate; }
            if (task3startdate != null && task3startdate.Length >= 6)
            {
                date3start = Convert.ToDateTime(task3startdate);

            }
            else { date3start = tqtrend; }

            if (!PTBPercentComplete3.Contains("100"))
            {

                int res3 = DateTime.Compare(tqtrend, date3start);
                if (PTBBehindSchedule3.Contains("Yes"))
                {
                    ActualDate3.Text = "Behind*"; TaskisLate3 = "Black";
                }
                else
                {
                    if (res3 > 0) { ActualDate3.Text = "Behind*"; TaskisLate3 = "Black"; }
                    if (res3 < 0) { ActualDate3.Text = task3actualdate; TaskisLate3 = "Black"; }
                }
            }
            else { ActualDate3.Text = task3actualdate; }
            Color color3 = new Color() { Val = TaskisLate3 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties22.Append(color3);
            //  text17 = ActualDate2;
            // text12 = ActualDate1;

            text22 = ActualDate3; //"Ad3";


            run22.Append(runProperties22);
            run22.Append(text22);

            paragraph21.Append(paragraphProperties21);
            paragraph21.Append(run22);

            tableCell20.Append(tableCellProperties20);
            tableCell20.Append(paragraph21);

            tableRow4.Append(tableCell16);
            tableRow4.Append(tableCell17);
            // tableRow4.Append(tableCell18);
            tableRow4.Append(tableCell19);
            tableRow4.Append(tableCell20);

            TableRow tableRow5 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell21 = new TableCell();

            TableCellProperties tableCellProperties21 = new TableCellProperties();
            TableCellWidth tableCellWidth21 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties21.Append(tableCellWidth21);

            Paragraph paragraph22 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties22 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId22 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties22 = new ParagraphMarkRunProperties();
            Bold bold31 = new Bold() { Val = false };
            FontSize fontSize44 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript44 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties22.Append(bold31);
            paragraphMarkRunProperties22.Append(fontSize44);
            paragraphMarkRunProperties22.Append(fontSizeComplexScript44);

            paragraphProperties22.Append(paragraphStyleId22);
            paragraphProperties22.Append(paragraphMarkRunProperties22);

            Run run23 = new Run();

            RunProperties runProperties23 = new RunProperties();
            Bold bold32 = new Bold() { Val = false };
            FontSize fontSize45 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript45 = new FontSizeComplexScript() { Val = "24" };

            runProperties23.Append(bold32);
            runProperties23.Append(fontSize45);
            runProperties23.Append(fontSizeComplexScript45);
            Text text23 = new Text();
            text23.Text = "Task 4: " + PTBTaskName4;

            run23.Append(runProperties23);
            run23.Append(text23);

            paragraph22.Append(paragraphProperties22);
            paragraph22.Append(run23);

            tableCell21.Append(tableCellProperties21);
            tableCell21.Append(paragraph22);

            TableCell tableCell22 = new TableCell();

            TableCellProperties tableCellProperties22 = new TableCellProperties();
            TableCellWidth tableCellWidth22 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties22.Append(tableCellWidth22);

            Paragraph paragraph23 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties23 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId23 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties23 = new ParagraphMarkRunProperties();
            Bold bold33 = new Bold() { Val = false };
            FontSize fontSize46 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript46 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties23.Append(bold33);
            paragraphMarkRunProperties23.Append(fontSize46);
            paragraphMarkRunProperties23.Append(fontSizeComplexScript46);

            paragraphProperties23.Append(paragraphStyleId23);
            paragraphProperties23.Append(paragraphMarkRunProperties23);

            Run run24 = new Run();

            RunProperties runProperties24 = new RunProperties();
            Bold bold34 = new Bold() { Val = false };
            FontSize fontSize47 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript47 = new FontSizeComplexScript() { Val = "24" };

            runProperties24.Append(bold34);
            runProperties24.Append(fontSize47);
            runProperties24.Append(fontSizeComplexScript47);
            Text text24 = new Text();
            text24.Text = PTBPercentComplete4 + " %";//"P4";

            run24.Append(runProperties24);
            run24.Append(text24);

            paragraph23.Append(paragraphProperties23);
            paragraph23.Append(run24);

            tableCell22.Append(tableCellProperties22);
            tableCell22.Append(paragraph23);

            TableCell tableCell24 = new TableCell();

            TableCellProperties tableCellProperties24 = new TableCellProperties();
            TableCellWidth tableCellWidth24 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties24.Append(tableCellWidth24);

            Paragraph paragraph25 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties25 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId25 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification17 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties25 = new ParagraphMarkRunProperties();
            Bold bold37 = new Bold() { Val = false };
            FontSize fontSize50 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript50 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties25.Append(bold37);
            paragraphMarkRunProperties25.Append(fontSize50);
            paragraphMarkRunProperties25.Append(fontSizeComplexScript50);

            paragraphProperties25.Append(paragraphStyleId25);
            paragraphProperties25.Append(justification17);
            paragraphProperties25.Append(paragraphMarkRunProperties25);

            Run run26 = new Run();

            RunProperties runProperties26 = new RunProperties();
            Bold bold38 = new Bold() { Val = false };
            FontSize fontSize51 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript51 = new FontSizeComplexScript() { Val = "24" };

            runProperties26.Append(bold38);
            runProperties26.Append(fontSize51);
            runProperties26.Append(fontSizeComplexScript51);
            Text text26 = new Text();
            text26.Text = task4startdate; //"Pd4";

            run26.Append(runProperties26);
            run26.Append(text26);

            paragraph25.Append(paragraphProperties25);
            paragraph25.Append(run26);

            tableCell24.Append(tableCellProperties24);
            tableCell24.Append(paragraph25);

            TableCell tableCell25 = new TableCell();

            TableCellProperties tableCellProperties25 = new TableCellProperties();
            TableCellWidth tableCellWidth25 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties25.Append(tableCellWidth25);

            Paragraph paragraph26 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties26 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId26 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification18 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties26 = new ParagraphMarkRunProperties();
            Bold bold39 = new Bold() { Val = false };
            FontSize fontSize52 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript52 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties26.Append(bold39);
            paragraphMarkRunProperties26.Append(fontSize52);
            paragraphMarkRunProperties26.Append(fontSizeComplexScript52);

            paragraphProperties26.Append(paragraphStyleId26);
            paragraphProperties26.Append(justification18);
            paragraphProperties26.Append(paragraphMarkRunProperties26);

            Run run27 = new Run();

            RunProperties runProperties27 = new RunProperties();
            Bold bold40 = new Bold() { Val = false };
            //Color color4 = new Color() { Val = TaskisLate4 };
            FontSize fontSize53 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript53 = new FontSizeComplexScript() { Val = "24" };

            runProperties27.Append(bold40);
            // runProperties27.Append(color4);
            runProperties27.Append(fontSize53);
            runProperties27.Append(fontSizeComplexScript53);
            Text text27 = new Text();

            DateTime date4start = new DateTime();        //, date1act;
            DateTime date4act = new DateTime();
            Text ActualDate4 = new Text();
            if (task4actualdate != null && task4actualdate.Length >= 6)
            {
                date4act = Convert.ToDateTime(task4actualdate);

            }
            else { date4act = tqtrend; ActualDate4.Text = task4actualdate; }
            if (task4startdate != null && task4startdate.Length >= 6)
            {
                date4start = Convert.ToDateTime(task4startdate);

            }
            else { date4start = tqtrend; }

            if (!PTBPercentComplete4.Contains("100"))
            {

                int res4 = DateTime.Compare(tqtrend, date4start);

                if (PTBBehindSchedule4.Contains("Yes"))
                {
                    ActualDate4.Text = "Behind*"; TaskisLate4 = "Black";
                }
                else
                {
                    if (res4 > 0) { ActualDate4.Text = "Behind*"; TaskisLate4 = "Black"; }
                    if (res4 < 0) { ActualDate4.Text = task4actualdate; TaskisLate4 = "Black"; }
                }
            }
            else { ActualDate4.Text = task4actualdate; }
            Color color4 = new Color() { Val = TaskisLate4 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties27.Append(color4);


            text27 = ActualDate4; //"Ad4";

            run27.Append(runProperties27);
            run27.Append(text27);

            paragraph26.Append(paragraphProperties26);
            paragraph26.Append(run27);

            tableCell25.Append(tableCellProperties25);
            tableCell25.Append(paragraph26);

            tableRow5.Append(tableCell21);
            tableRow5.Append(tableCell22);
            //tableRow5.Append(tableCell23);
            tableRow5.Append(tableCell24);
            tableRow5.Append(tableCell25);

            TableRow tableRow6 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell26 = new TableCell();

            TableCellProperties tableCellProperties26 = new TableCellProperties();
            TableCellWidth tableCellWidth26 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties26.Append(tableCellWidth26);

            Paragraph paragraph27 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties27 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId27 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties27 = new ParagraphMarkRunProperties();
            Bold bold41 = new Bold() { Val = false };
            FontSize fontSize54 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript54 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties27.Append(bold41);
            paragraphMarkRunProperties27.Append(fontSize54);
            paragraphMarkRunProperties27.Append(fontSizeComplexScript54);

            paragraphProperties27.Append(paragraphStyleId27);
            paragraphProperties27.Append(paragraphMarkRunProperties27);

            Run run28 = new Run();

            RunProperties runProperties28 = new RunProperties();
            Bold bold42 = new Bold() { Val = false };
            FontSize fontSize55 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript55 = new FontSizeComplexScript() { Val = "24" };

            runProperties28.Append(bold42);
            runProperties28.Append(fontSize55);
            runProperties28.Append(fontSizeComplexScript55);
            Text text28 = new Text();
            text28.Text = "Task 5: " + PTBTaskName5;

            run28.Append(runProperties28);
            run28.Append(text28);

            paragraph27.Append(paragraphProperties27);
            paragraph27.Append(run28);

            tableCell26.Append(tableCellProperties26);
            tableCell26.Append(paragraph27);

            TableCell tableCell27 = new TableCell();

            TableCellProperties tableCellProperties27 = new TableCellProperties();
            TableCellWidth tableCellWidth27 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties27.Append(tableCellWidth27);

            Paragraph paragraph28 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00084644", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties28 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId28 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties28 = new ParagraphMarkRunProperties();
            Bold bold43 = new Bold() { Val = false };
            FontSize fontSize56 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript56 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties28.Append(bold43);
            paragraphMarkRunProperties28.Append(fontSize56);
            paragraphMarkRunProperties28.Append(fontSizeComplexScript56);

            paragraphProperties28.Append(paragraphStyleId28);
            paragraphProperties28.Append(paragraphMarkRunProperties28);

            Run run29 = new Run();

            RunProperties runProperties29 = new RunProperties();
            Bold bold44 = new Bold() { Val = false };
            FontSize fontSize57 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript57 = new FontSizeComplexScript() { Val = "24" };

            runProperties29.Append(bold44);
            runProperties29.Append(fontSize57);
            runProperties29.Append(fontSizeComplexScript57);
            Text text29 = new Text();
            text29.Text = PTBPercentComplete5 + " %";//"P5";

            run29.Append(runProperties29);
            run29.Append(text29);

            paragraph28.Append(paragraphProperties28);
            paragraph28.Append(run29);

            tableCell27.Append(tableCellProperties27);
            tableCell27.Append(paragraph28);


            TableCell tableCell29 = new TableCell();

            TableCellProperties tableCellProperties29 = new TableCellProperties();
            TableCellWidth tableCellWidth29 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties29.Append(tableCellWidth29);

            Paragraph paragraph30 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties30 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId30 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification20 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties30 = new ParagraphMarkRunProperties();
            Bold bold47 = new Bold() { Val = false };
            FontSize fontSize60 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript60 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties30.Append(bold47);
            paragraphMarkRunProperties30.Append(fontSize60);
            paragraphMarkRunProperties30.Append(fontSizeComplexScript60);

            paragraphProperties30.Append(paragraphStyleId30);
            paragraphProperties30.Append(justification20);
            paragraphProperties30.Append(paragraphMarkRunProperties30);

            Run run31 = new Run();

            RunProperties runProperties31 = new RunProperties();
            Bold bold48 = new Bold() { Val = false };
            FontSize fontSize61 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript61 = new FontSizeComplexScript() { Val = "24" };

            runProperties31.Append(bold48);
            runProperties31.Append(fontSize61);
            runProperties31.Append(fontSizeComplexScript61);
            Text text31 = new Text();
            text31.Text = task5startdate; //"Pd5";

            run31.Append(runProperties31);
            run31.Append(text31);

            paragraph30.Append(paragraphProperties30);
            paragraph30.Append(run31);

            tableCell29.Append(tableCellProperties29);
            tableCell29.Append(paragraph30);

            TableCell tableCell30 = new TableCell();

            TableCellProperties tableCellProperties30 = new TableCellProperties();
            TableCellWidth tableCellWidth30 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties30.Append(tableCellWidth30);

            Paragraph paragraph31 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties31 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId31 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification21 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties31 = new ParagraphMarkRunProperties();
            Bold bold49 = new Bold() { Val = false };
            FontSize fontSize62 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript62 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties31.Append(bold49);
            paragraphMarkRunProperties31.Append(fontSize62);
            paragraphMarkRunProperties31.Append(fontSizeComplexScript62);

            paragraphProperties31.Append(paragraphStyleId31);
            paragraphProperties31.Append(justification21);
            paragraphProperties31.Append(paragraphMarkRunProperties31);

            Run run32 = new Run();

            RunProperties runProperties32 = new RunProperties();
            Bold bold50 = new Bold() { Val = false };
            // Color color5 = new Color() { Val = TaskisLate5 };
            FontSize fontSize63 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript63 = new FontSizeComplexScript() { Val = "24" };

            runProperties32.Append(bold50);
            //   runProperties32.Append(color5);
            runProperties32.Append(fontSize63);
            runProperties32.Append(fontSizeComplexScript63);
            Text text32 = new Text();

            DateTime date5start = new DateTime();        //, date1act;
            DateTime date5act = new DateTime();
            Text ActualDate5 = new Text();
            if (task5actualdate != null && task5actualdate.Length >= 6)
            {
                date5act = Convert.ToDateTime(task5actualdate);

            }
            else { date5act = tqtrend; ActualDate5.Text = task5actualdate; }
            if (task5startdate != null && task5startdate.Length >= 6)
            {
                date5start = Convert.ToDateTime(task5startdate);

            }
            else { date5start = tqtrend; }

            if (!PTBPercentComplete5.Contains("100"))
            {

                int res5 = DateTime.Compare(tqtrend, date5start);

                if (PTBBehindSchedule5.Contains("Yes"))
                {
                    ActualDate5.Text = "Behind*"; TaskisLate5 = "Black";
                }
                else
                {
                    if (res5 > 0) { ActualDate5.Text = "Behind*"; TaskisLate5 = "Black"; }
                    if (res5 < 0) { ActualDate5.Text = task5actualdate; TaskisLate5 = "Black"; }
                }
            }
            else { ActualDate5.Text = task5actualdate; }
            Color color5 = new Color() { Val = TaskisLate5 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties32.Append(color5);
            //  text17 = ActualDate4;
            // text12 = ActualDate1;


            text32 = ActualDate5; //task5actualdate; //"Ad5";


            run32.Append(runProperties32);
            run32.Append(text32);

            paragraph31.Append(paragraphProperties31);
            paragraph31.Append(run32);

            tableCell30.Append(tableCellProperties30);
            tableCell30.Append(paragraph31);

            tableRow6.Append(tableCell26);
            tableRow6.Append(tableCell27);
            // tableRow6.Append(tableCell28);
            tableRow6.Append(tableCell29);
            tableRow6.Append(tableCell30);

            TableRow tableRow7 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell31 = new TableCell();

            TableCellProperties tableCellProperties31 = new TableCellProperties();
            TableCellWidth tableCellWidth31 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties31.Append(tableCellWidth31);

            Paragraph paragraph32 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties32 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId32 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties32 = new ParagraphMarkRunProperties();
            Bold bold51 = new Bold() { Val = false };
            FontSize fontSize64 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript64 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties32.Append(bold51);
            paragraphMarkRunProperties32.Append(fontSize64);
            paragraphMarkRunProperties32.Append(fontSizeComplexScript64);

            paragraphProperties32.Append(paragraphStyleId32);
            paragraphProperties32.Append(paragraphMarkRunProperties32);

            Run run33 = new Run();

            RunProperties runProperties33 = new RunProperties();
            Bold bold52 = new Bold() { Val = false };
            FontSize fontSize65 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript65 = new FontSizeComplexScript() { Val = "24" };

            runProperties33.Append(bold52);
            runProperties33.Append(fontSize65);
            runProperties33.Append(fontSizeComplexScript65);
            Text text33 = new Text();
            text33.Text = "Task 6: " + PTBTaskName6;

            run33.Append(runProperties33);
            run33.Append(text33);

            paragraph32.Append(paragraphProperties32);
            paragraph32.Append(run33);

            tableCell31.Append(tableCellProperties31);
            tableCell31.Append(paragraph32);

            TableCell tableCell32 = new TableCell();

            TableCellProperties tableCellProperties32 = new TableCellProperties();
            TableCellWidth tableCellWidth32 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties32.Append(tableCellWidth32);

            Paragraph paragraph33 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties33 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId33 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties33 = new ParagraphMarkRunProperties();
            Bold bold53 = new Bold() { Val = false };
            FontSize fontSize66 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript66 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties33.Append(bold53);
            paragraphMarkRunProperties33.Append(fontSize66);
            paragraphMarkRunProperties33.Append(fontSizeComplexScript66);

            paragraphProperties33.Append(paragraphStyleId33);
            paragraphProperties33.Append(paragraphMarkRunProperties33);

            Run run34 = new Run();

            RunProperties runProperties34 = new RunProperties();
            Bold bold54 = new Bold() { Val = false };
            FontSize fontSize67 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript67 = new FontSizeComplexScript() { Val = "24" };

            runProperties34.Append(bold54);
            runProperties34.Append(fontSize67);
            runProperties34.Append(fontSizeComplexScript67);
            Text text34 = new Text();
            text34.Text = PTBPercentComplete6 + " %";//"P6";

            run34.Append(runProperties34);
            run34.Append(text34);

            paragraph33.Append(paragraphProperties33);
            paragraph33.Append(run34);

            tableCell32.Append(tableCellProperties32);
            tableCell32.Append(paragraph33);


            TableCell tableCell34 = new TableCell();

            TableCellProperties tableCellProperties34 = new TableCellProperties();
            TableCellWidth tableCellWidth34 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties34.Append(tableCellWidth34);

            Paragraph paragraph35 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties35 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId35 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification23 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties35 = new ParagraphMarkRunProperties();
            Bold bold57 = new Bold() { Val = false };
            FontSize fontSize70 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript70 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties35.Append(bold57);
            paragraphMarkRunProperties35.Append(fontSize70);
            paragraphMarkRunProperties35.Append(fontSizeComplexScript70);

            paragraphProperties35.Append(paragraphStyleId35);
            paragraphProperties35.Append(justification23);
            paragraphProperties35.Append(paragraphMarkRunProperties35);

            Run run36 = new Run();

            RunProperties runProperties36 = new RunProperties();
            Bold bold58 = new Bold() { Val = false };
            FontSize fontSize71 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript71 = new FontSizeComplexScript() { Val = "24" };

            runProperties36.Append(bold58);
            runProperties36.Append(fontSize71);
            runProperties36.Append(fontSizeComplexScript71);
            Text text36 = new Text();
            text36.Text = task6startdate; //"Pd6";

            run36.Append(runProperties36);
            run36.Append(text36);

            paragraph35.Append(paragraphProperties35);
            paragraph35.Append(run36);

            tableCell34.Append(tableCellProperties34);
            tableCell34.Append(paragraph35);

            TableCell tableCell35 = new TableCell();

            TableCellProperties tableCellProperties35 = new TableCellProperties();
            TableCellWidth tableCellWidth35 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties35.Append(tableCellWidth35);

            Paragraph paragraph36 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties36 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId36 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification24 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties36 = new ParagraphMarkRunProperties();
            Bold bold59 = new Bold() { Val = false };
            FontSize fontSize72 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript72 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties36.Append(bold59);
            paragraphMarkRunProperties36.Append(fontSize72);
            paragraphMarkRunProperties36.Append(fontSizeComplexScript72);

            paragraphProperties36.Append(paragraphStyleId36);
            paragraphProperties36.Append(justification24);
            paragraphProperties36.Append(paragraphMarkRunProperties36);

            Run run37 = new Run();

            RunProperties runProperties37 = new RunProperties();
            Bold bold60 = new Bold() { Val = false };
            // Color color6 = new Color() { Val = TaskisLate6 };
            FontSize fontSize73 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript73 = new FontSizeComplexScript() { Val = "24" };

            runProperties37.Append(bold60);
            //runProperties37.Append(color6);
            runProperties37.Append(fontSize73);
            runProperties37.Append(fontSizeComplexScript73);
            Text text37 = new Text();

            DateTime date6start = new DateTime();        //, date1act;
            DateTime date6act = new DateTime();
            Text ActualDate6 = new Text();
            if (task6actualdate != null && task6actualdate.Length >= 6)
            {
                date6act = Convert.ToDateTime(task6actualdate);

            }
            else { date6act = tqtrend; ActualDate6.Text = task6actualdate; }
            if (task6startdate != null && task6startdate.Length >= 6)
            {
                date6start = Convert.ToDateTime(task6startdate);

            }
            else { date6start = tqtrend; }

            if (!PTBPercentComplete6.Contains("100"))
            {

                int res6 = DateTime.Compare(tqtrend, date6start);

                if (PTBBehindSchedule6.Contains("Yes"))
                {
                    ActualDate6.Text = "Behind*"; TaskisLate6 = "Black";
                }
                else
                {
                    if (res6 > 0) { ActualDate6.Text = "Behind*"; TaskisLate6 = "Black"; }
                    if (res6 < 0) { ActualDate6.Text = task6actualdate; TaskisLate6 = "Black"; }
                }
            }
            else { ActualDate6.Text = task6actualdate; }
            Color color6 = new Color() { Val = TaskisLate6 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties37.Append(color6);


            text37 = ActualDate6; //task6actualdate; //"Ad6";
            // text37.Text = task6actualdate; //"Ad6";

            run37.Append(runProperties37);
            run37.Append(text37);

            paragraph36.Append(paragraphProperties36);
            paragraph36.Append(run37);

            tableCell35.Append(tableCellProperties35);
            tableCell35.Append(paragraph36);

            tableRow7.Append(tableCell31);
            tableRow7.Append(tableCell32);
            // tableRow7.Append(tableCell33);
            tableRow7.Append(tableCell34);
            tableRow7.Append(tableCell35);

            TableRow tableRow8 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "00EA2820", RsidTableRowProperties = "00815374" };

            TableCell tableCell36 = new TableCell();

            TableCellProperties tableCellProperties36 = new TableCellProperties();
            TableCellWidth tableCellWidth36 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties36.Append(tableCellWidth36);

            Paragraph paragraph37 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties37 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId37 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties37 = new ParagraphMarkRunProperties();
            Bold bold61 = new Bold() { Val = false };
            FontSize fontSize74 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript74 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties37.Append(bold61);
            paragraphMarkRunProperties37.Append(fontSize74);
            paragraphMarkRunProperties37.Append(fontSizeComplexScript74);

            paragraphProperties37.Append(paragraphStyleId37);
            paragraphProperties37.Append(paragraphMarkRunProperties37);

            Run run38 = new Run();

            RunProperties runProperties38 = new RunProperties();
            Bold bold62 = new Bold() { Val = false };
            FontSize fontSize75 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript75 = new FontSizeComplexScript() { Val = "24" };

            runProperties38.Append(bold62);
            runProperties38.Append(fontSize75);
            runProperties38.Append(fontSizeComplexScript75);
            Text text38 = new Text();
            text38.Text = "Task 7: " + PTBTaskName7;

            run38.Append(runProperties38);
            run38.Append(text38);

            paragraph37.Append(paragraphProperties37);
            paragraph37.Append(run38);

            tableCell36.Append(tableCellProperties36);
            tableCell36.Append(paragraph37);

            TableCell tableCell37 = new TableCell();

            TableCellProperties tableCellProperties37 = new TableCellProperties();
            TableCellWidth tableCellWidth37 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties37.Append(tableCellWidth37);

            Paragraph paragraph38 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties38 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId38 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties38 = new ParagraphMarkRunProperties();
            Bold bold63 = new Bold() { Val = false };
            FontSize fontSize76 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript76 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties38.Append(bold63);
            paragraphMarkRunProperties38.Append(fontSize76);
            paragraphMarkRunProperties38.Append(fontSizeComplexScript76);

            paragraphProperties38.Append(paragraphStyleId38);
            paragraphProperties38.Append(paragraphMarkRunProperties38);

            Run run39 = new Run();

            RunProperties runProperties39 = new RunProperties();
            Bold bold64 = new Bold() { Val = false };
            FontSize fontSize77 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript77 = new FontSizeComplexScript() { Val = "24" };

            runProperties39.Append(bold64);
            runProperties39.Append(fontSize77);
            runProperties39.Append(fontSizeComplexScript77);
            Text text39 = new Text();
            text39.Text = PTBPercentComplete7 + " %";//"P7";

            run39.Append(runProperties39);
            run39.Append(text39);

            paragraph38.Append(paragraphProperties38);
            paragraph38.Append(run39);

            tableCell37.Append(tableCellProperties37);
            tableCell37.Append(paragraph38);

            TableCell tableCell39 = new TableCell();

            TableCellProperties tableCellProperties39 = new TableCellProperties();
            TableCellWidth tableCellWidth39 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties39.Append(tableCellWidth39);

            Paragraph paragraph40 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties40 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId40 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification26 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties40 = new ParagraphMarkRunProperties();
            Bold bold67 = new Bold() { Val = false };
            FontSize fontSize80 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript80 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties40.Append(bold67);
            paragraphMarkRunProperties40.Append(fontSize80);
            paragraphMarkRunProperties40.Append(fontSizeComplexScript80);

            paragraphProperties40.Append(paragraphStyleId40);
            paragraphProperties40.Append(justification26);
            paragraphProperties40.Append(paragraphMarkRunProperties40);

            Run run41 = new Run();

            RunProperties runProperties41 = new RunProperties();
            Bold bold68 = new Bold() { Val = false };
            FontSize fontSize81 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript81 = new FontSizeComplexScript() { Val = "24" };

            runProperties41.Append(bold68);
            runProperties41.Append(fontSize81);
            runProperties41.Append(fontSizeComplexScript81);
            Text text41 = new Text();
            text41.Text = task7startdate; //"Pd7";

            run41.Append(runProperties41);
            run41.Append(text41);

            paragraph40.Append(paragraphProperties40);
            paragraph40.Append(run41);

            tableCell39.Append(tableCellProperties39);
            tableCell39.Append(paragraph40);

            TableCell tableCell40 = new TableCell();

            TableCellProperties tableCellProperties40 = new TableCellProperties();
            TableCellWidth tableCellWidth40 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties40.Append(tableCellWidth40);

            Paragraph paragraph41 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "00EA2820", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties41 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId41 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification27 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties41 = new ParagraphMarkRunProperties();
            Bold bold69 = new Bold() { Val = false };
            FontSize fontSize82 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript82 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties41.Append(bold69);
            paragraphMarkRunProperties41.Append(fontSize82);
            paragraphMarkRunProperties41.Append(fontSizeComplexScript82);

            paragraphProperties41.Append(paragraphStyleId41);
            paragraphProperties41.Append(justification27);
            paragraphProperties41.Append(paragraphMarkRunProperties41);

            Run run42 = new Run();

            RunProperties runProperties42 = new RunProperties();
            Bold bold70 = new Bold() { Val = false };
            // Color color7 = new Color() { Val = TaskisLate7 };
            FontSize fontSize83 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript83 = new FontSizeComplexScript() { Val = "24" };

            runProperties42.Append(bold70);
            // runProperties42.Append(color7);
            runProperties42.Append(fontSize83);
            runProperties42.Append(fontSizeComplexScript83);
            Text text42 = new Text();

            DateTime date7start = new DateTime();        //, date1act;
            DateTime date7act = new DateTime();
            Text ActualDate7 = new Text();
            if (task7actualdate != null && task7actualdate.Length >= 6)
            {
                date7act = Convert.ToDateTime(task7actualdate);

            }
            else { date7act = tqtrend; ActualDate7.Text = task7actualdate; }
            if (task7startdate != null && task7startdate.Length >= 6)
            {
                date7start = Convert.ToDateTime(task7startdate);

            }
            else { date7start = tqtrend; }

            if (!PTBPercentComplete7.Contains("100"))
            {

                int res7 = DateTime.Compare(tqtrend, date7start);
                if (PTBBehindSchedule7.Contains("Yes"))
                {
                    ActualDate7.Text = "Behind*"; TaskisLate7 = "Black";
                }
                else
                {
                    if (res7 > 0) { ActualDate7.Text = "Behind*"; TaskisLate7 = "Black"; }
                    if (res7 < 0) { ActualDate7.Text = task7actualdate; TaskisLate7 = "Black"; }
                }
            }
            else { ActualDate7.Text = task7actualdate; }
            Color color7 = new Color() { Val = TaskisLate7 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties42.Append(color7);  //which run?
            text42 = ActualDate7; //task7actualdate; //"Ad7";

            // text42.Text = task7actualdate; //"Ad7";

            run42.Append(runProperties42);
            run42.Append(text42);

            paragraph41.Append(paragraphProperties41);
            paragraph41.Append(run42);

            tableCell40.Append(tableCellProperties40);
            tableCell40.Append(paragraph41);

            tableRow8.Append(tableCell36);
            tableRow8.Append(tableCell37);
            // tableRow8.Append(tableCell38);
            tableRow8.Append(tableCell39);
            tableRow8.Append(tableCell40);

            TableRow tableRow9 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "000B7D63", RsidTableRowProperties = "00815374" };

            TableCell tableCell41 = new TableCell();

            TableCellProperties tableCellProperties41 = new TableCellProperties();
            TableCellWidth tableCellWidth41 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties41.Append(tableCellWidth41);

            Paragraph paragraph42 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties42 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId42 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties42 = new ParagraphMarkRunProperties();
            Bold bold71 = new Bold() { Val = false };
            FontSize fontSize84 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript84 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties42.Append(bold71);
            paragraphMarkRunProperties42.Append(fontSize84);
            paragraphMarkRunProperties42.Append(fontSizeComplexScript84);

            paragraphProperties42.Append(paragraphStyleId42);
            paragraphProperties42.Append(paragraphMarkRunProperties42);

            Run run43 = new Run();

            RunProperties runProperties43 = new RunProperties();
            Bold bold72 = new Bold() { Val = false };
            FontSize fontSize85 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript85 = new FontSizeComplexScript() { Val = "24" };

            runProperties43.Append(bold72);
            runProperties43.Append(fontSize85);
            runProperties43.Append(fontSizeComplexScript85);
            Text text43 = new Text();
            text43.Text = "Task 8: " + PTBTaskName8;

            run43.Append(runProperties43);
            run43.Append(text43);

            paragraph42.Append(paragraphProperties42);
            paragraph42.Append(run43);

            tableCell41.Append(tableCellProperties41);
            tableCell41.Append(paragraph42);

            TableCell tableCell42 = new TableCell();

            TableCellProperties tableCellProperties42 = new TableCellProperties();
            TableCellWidth tableCellWidth42 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties42.Append(tableCellWidth42);

            Paragraph paragraph43 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties43 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId43 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties43 = new ParagraphMarkRunProperties();
            Bold bold73 = new Bold() { Val = false };
            FontSize fontSize86 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript86 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties43.Append(bold73);
            paragraphMarkRunProperties43.Append(fontSize86);
            paragraphMarkRunProperties43.Append(fontSizeComplexScript86);

            paragraphProperties43.Append(paragraphStyleId43);
            paragraphProperties43.Append(paragraphMarkRunProperties43);

            Run run44 = new Run();

            RunProperties runProperties44 = new RunProperties();
            Bold bold74 = new Bold() { Val = false };
            FontSize fontSize87 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript87 = new FontSizeComplexScript() { Val = "24" };

            runProperties44.Append(bold74);
            runProperties44.Append(fontSize87);
            runProperties44.Append(fontSizeComplexScript87);
            Text text44 = new Text();
            text44.Text = PTBPercentComplete8 + " %";//"P8";

            run44.Append(runProperties44);
            run44.Append(text44);

            paragraph43.Append(paragraphProperties43);
            paragraph43.Append(run44);

            tableCell42.Append(tableCellProperties42);
            tableCell42.Append(paragraph43);
            TableCell tableCell44 = new TableCell();

            TableCellProperties tableCellProperties44 = new TableCellProperties();
            TableCellWidth tableCellWidth44 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties44.Append(tableCellWidth44);

            Paragraph paragraph45 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties45 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId45 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification29 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties45 = new ParagraphMarkRunProperties();
            Bold bold77 = new Bold() { Val = false };
            FontSize fontSize90 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript90 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties45.Append(bold77);
            paragraphMarkRunProperties45.Append(fontSize90);
            paragraphMarkRunProperties45.Append(fontSizeComplexScript90);

            paragraphProperties45.Append(paragraphStyleId45);
            paragraphProperties45.Append(justification29);
            paragraphProperties45.Append(paragraphMarkRunProperties45);
            Run run46 = new Run();

            RunProperties runProperties46 = new RunProperties();
            Bold bold78 = new Bold() { Val = false };
            FontSize fontSize91 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript91 = new FontSizeComplexScript() { Val = "24" };

            runProperties46.Append(bold78);
            runProperties46.Append(fontSize91);
            runProperties46.Append(fontSizeComplexScript91);
            Text text46 = new Text();
            text46.Text = task8startdate; //"Pd8";

            run46.Append(runProperties46);
            run46.Append(text46);

            paragraph45.Append(paragraphProperties45);
            paragraph45.Append(run46);

            tableCell44.Append(tableCellProperties44);
            tableCell44.Append(paragraph45);

            TableCell tableCell45 = new TableCell();

            TableCellProperties tableCellProperties45 = new TableCellProperties();
            TableCellWidth tableCellWidth45 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties45.Append(tableCellWidth45);

            Paragraph paragraph46 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties46 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId46 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification30 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties46 = new ParagraphMarkRunProperties();
            Bold bold79 = new Bold() { Val = false };
            FontSize fontSize92 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript92 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties46.Append(bold79);
            paragraphMarkRunProperties46.Append(fontSize92);
            paragraphMarkRunProperties46.Append(fontSizeComplexScript92);

            paragraphProperties46.Append(paragraphStyleId46);
            paragraphProperties46.Append(justification30);
            paragraphProperties46.Append(paragraphMarkRunProperties46);

            Run run47 = new Run();

            RunProperties runProperties47 = new RunProperties();
            Bold bold80 = new Bold() { Val = false };
            //  Color color8 = new Color() { Val = TaskisLate8 };
            FontSize fontSize93 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript93 = new FontSizeComplexScript() { Val = "24" };

            runProperties47.Append(bold80);
            //  runProperties47.Append(color8);
            runProperties47.Append(fontSize93);
            runProperties47.Append(fontSizeComplexScript93);
            Text text47 = new Text();

            DateTime date8start = new DateTime();        //, date1act;
            DateTime date8act = new DateTime();
            Text ActualDate8 = new Text();
            if (task8actualdate != null && task8actualdate.Length >= 6)
            {
                date8act = Convert.ToDateTime(task8actualdate);

            }
            else { date8act = tqtrend; ActualDate8.Text = task8actualdate; }
            if (task8startdate != null && task8startdate.Length >= 6)
            {
                date8start = Convert.ToDateTime(task8startdate);

            }
            else { date8start = tqtrend; }

            if (!PTBPercentComplete8.Contains("100"))
            {

                int res8 = DateTime.Compare(tqtrend, date8start);

                if (PTBBehindSchedule8.Contains("Yes"))
                {
                    ActualDate8.Text = "Behind*"; TaskisLate8 = "Black";
                }
                else
                {
                    if (res8 > 0) { ActualDate8.Text = "Behind*"; TaskisLate8 = "Black"; }
                    if (res8 < 0) { ActualDate8.Text = task8actualdate; TaskisLate8 = "Black"; }
                }
            }
            else { ActualDate8.Text = task8actualdate; }
            Color color8 = new Color() { Val = TaskisLate8 }; //PDlate1 };
                                                              //runProperties12.Append(color1);
            runProperties47.Append(color8);  //which run?
            //  text17 = ActualDate4;
            // text12 = ActualDate1;
            text47 = ActualDate8; //task7actualdate; //"Ad8";
            //text47.Text = task8actualdate; //"Ad8";
            run47.Append(runProperties47);
            run47.Append(text47);
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            paragraph46.Append(paragraphProperties46);
            paragraph46.Append(run47);
            paragraph46.Append(bookmarkStart1);
            paragraph46.Append(bookmarkEnd1);

            tableCell45.Append(tableCellProperties45);
            tableCell45.Append(paragraph46);

            tableRow9.Append(tableCell41);
            tableRow9.Append(tableCell42);
            // tableRow9.Append(tableCell43);
            tableRow9.Append(tableCell44);
            tableRow9.Append(tableCell45);
            ////////////////////////////////////////////////////////////

            // Additions for the extra 2 rows  March 2016 BR

            //////////////////////////////////////////////////////////


            TableRow tableRow10 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "000B7D63", RsidTableRowProperties = "00815374" };

            TableCell tableCell6790 = new TableCell();  //k

            TableCellProperties tableCellProperties6790 = new TableCellProperties();
            TableCellWidth tableCellWidth6790 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties6790.Append(tableCellWidth6790);

            Paragraph paragraph6790 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties6790 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId6790 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties6790 = new ParagraphMarkRunProperties();
            Bold bold6790 = new Bold() { Val = false };
            FontSize fontSize6790 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript6790 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties6790.Append(bold6790);
            paragraphMarkRunProperties6790.Append(fontSize6790);
            paragraphMarkRunProperties6790.Append(fontSizeComplexScript6790);

            paragraphProperties6790.Append(paragraphStyleId6790);
            paragraphProperties6790.Append(paragraphMarkRunProperties6790);

            Run run6790 = new Run();

            RunProperties runProperties6790 = new RunProperties();
            Bold bold6791 = new Bold() { Val = false };
            FontSize fontSize6791 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript6791 = new FontSizeComplexScript() { Val = "24" };

            runProperties6790.Append(bold6791);
            runProperties6790.Append(fontSize6791);
            runProperties6790.Append(fontSizeComplexScript6791);
            Text text6790 = new Text();
            text6790.Text = "Task 9: " + PTBTaskName9;

            run6790.Append(runProperties6790);
            run6790.Append(text6790);

            paragraph6790.Append(paragraphProperties6790);
            paragraph6790.Append(run6790);

            tableCell6790.Append(tableCellProperties6790);
            tableCell6790.Append(paragraph6790);

            TableCell tableCell9650 = new TableCell();

            TableCellProperties tableCellProperties9650 = new TableCellProperties();
            TableCellWidth tableCellWidth9650 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties9650.Append(tableCellWidth9650);

            Paragraph paragraph9650 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties9650 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId9650 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties9650 = new ParagraphMarkRunProperties();
            Bold bold9650 = new Bold() { Val = false };
            FontSize fontSize9650 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript9650 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties9650.Append(bold9650);
            paragraphMarkRunProperties9650.Append(fontSize9650);
            paragraphMarkRunProperties9650.Append(fontSizeComplexScript9650);

            paragraphProperties9650.Append(paragraphStyleId9650);
            paragraphProperties9650.Append(paragraphMarkRunProperties9650);

            Run run9650 = new Run();

            RunProperties runProperties9650 = new RunProperties();
            Bold bold9651 = new Bold() { Val = false };
            FontSize fontSize9651 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript9651 = new FontSizeComplexScript() { Val = "24" };

            runProperties9650.Append(bold9651);
            runProperties9650.Append(fontSize9651);
            runProperties9650.Append(fontSizeComplexScript9651);
            Text text9650 = new Text();
            text9650.Text = PTBPercentComplete9 + " %";//"P9";

            run9650.Append(runProperties9650);
            run9650.Append(text9650);

            paragraph9650.Append(paragraphProperties9650);
            paragraph9650.Append(run9650);

            tableCell9650.Append(tableCellProperties9650);
            tableCell9650.Append(paragraph9650);

            TableCell tableCell1849 = new TableCell();

            TableCellProperties tableCellProperties1849 = new TableCellProperties();
            TableCellWidth tableCellWidth1849 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties1849.Append(tableCellWidth1849);

            Paragraph paragraph1849 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties1849 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId1849 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification1849 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties1849 = new ParagraphMarkRunProperties();
            Bold bold1849 = new Bold() { Val = false };
            FontSize fontSize1849 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript1849 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties1849.Append(bold1849);
            paragraphMarkRunProperties1849.Append(fontSize1849);
            paragraphMarkRunProperties1849.Append(fontSizeComplexScript1849);

            paragraphProperties1849.Append(paragraphStyleId1849);
            paragraphProperties1849.Append(justification1849);
            paragraphProperties1849.Append(paragraphMarkRunProperties1849);

            Run run1849 = new Run();

            RunProperties runProperties1849 = new RunProperties();
            Bold bold1850 = new Bold() { Val = false };
            FontSize fontSize1850 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript1850 = new FontSizeComplexScript() { Val = "24" };

            runProperties1849.Append(bold1850);
            runProperties1849.Append(fontSize1850);
            runProperties1849.Append(fontSizeComplexScript1850);
            Text text1849 = new Text();
            text1849.Text = task9startdate; //"Pd9";

            run1849.Append(runProperties1849);
            run1849.Append(text1849);

            paragraph1849.Append(paragraphProperties1849);
            paragraph1849.Append(run1849);

            tableCell1849.Append(tableCellProperties1849);
            tableCell1849.Append(paragraph1849);

            TableCell tableCell1880 = new TableCell();

            TableCellProperties tableCellProperties1880 = new TableCellProperties();
            TableCellWidth tableCellWidth1880 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties1880.Append(tableCellWidth1880);

            Paragraph paragraph1880 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties1880 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId1880 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification1880 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties1880 = new ParagraphMarkRunProperties();
            Bold bold1880 = new Bold() { Val = false };
            FontSize fontSize1880 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript1880 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties1880.Append(bold1880);
            paragraphMarkRunProperties1880.Append(fontSize1880);
            paragraphMarkRunProperties1880.Append(fontSizeComplexScript1880);

            paragraphProperties1880.Append(paragraphStyleId1880);
            paragraphProperties1880.Append(justification1880);
            paragraphProperties1880.Append(paragraphMarkRunProperties1880);

            Run run1880 = new Run();
            RunProperties runProperties1880 = new RunProperties();
            Bold bold1881 = new Bold() { Val = false };
            FontSize fontSize1881 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript1881 = new FontSizeComplexScript() { Val = "24" };

            runProperties1880.Append(bold1881);
            runProperties1880.Append(fontSize1881);
            runProperties1880.Append(fontSizeComplexScript1881);
            Text text1880 = new Text();
            #region date9
            DateTime date9start = new DateTime();        //, date1act;
            DateTime date9act = new DateTime();
            Text ActualDate9 = new Text();
            if (task9actualdate != null && task9actualdate.Length >= 6)
            {
                date9act = Convert.ToDateTime(task9actualdate);

            }
            else { date9act = tqtrend; ActualDate9.Text = task9actualdate; }
            if (task9startdate != null && task9startdate.Length >= 6)
            {
                date9start = Convert.ToDateTime(task9startdate);

            }
            else { date9start = tqtrend; }

            if (!PTBPercentComplete9.Contains("90"))
            {

                int res9 = DateTime.Compare(tqtrend, date9start);

                if (PTBBehindSchedule9.Contains("Yes"))
                {
                    ActualDate9.Text = "Behind*"; TaskisLate9 = "Black";
                }
                else
                {
                    if (res9 > 0) { ActualDate9.Text = "Behind*"; TaskisLate9 = "Black"; }
                    if (res9 < 0) { ActualDate9.Text = task9actualdate; TaskisLate9 = "Black"; }
                }
            }
            else { ActualDate9.Text = task9actualdate; }
            #endregion
            Color color9 = new Color() { Val = TaskisLate9 }; //PDlate1 };
            runProperties1880.Append(color9);  //which run?
            text1880 = ActualDate9; //task9actualdate; //"Ad9";
            run1880.Append(runProperties1880);
            run1880.Append(text1880);

            paragraph1880.Append(paragraphProperties1880);
            paragraph1880.Append(run1880);
            //  paragraph93.Append(bookmarkStart1);   // ? TODO? if it causes problems remove bookmarks
            //   paragraph93.Append(bookmarkEnd1);

            tableCell1880.Append(tableCellProperties1880);
            tableCell1880.Append(paragraph1880);
            //
            tableRow10.Append(tableCell6790);
            tableRow10.Append(tableCell9650);
            tableRow10.Append(tableCell1849);
            tableRow10.Append(tableCell1880);
            /////////////////////////////////////////////////////////////////////////////////
            TableRow tableRow11 = new TableRow() { RsidTableRowMarkRevision = "00987010", RsidTableRowAddition = "000B7D63", RsidTableRowProperties = "00815374" };

            TableCell tableCell8300 = new TableCell();  //k

            TableCellProperties tableCellProperties8300 = new TableCellProperties();
            TableCellWidth tableCellWidth8300 = new TableCellWidth() { Width = "6570", Type = TableWidthUnitValues.Dxa };

            tableCellProperties8300.Append(tableCellWidth8300);

            Paragraph paragraph8300 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "00CA4394", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties8300 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId8300 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties8300 = new ParagraphMarkRunProperties();
            Bold bold8300 = new Bold() { Val = false };
            FontSize fontSize8300 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript8300 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties8300.Append(bold8300);
            paragraphMarkRunProperties8300.Append(fontSize8300);
            paragraphMarkRunProperties8300.Append(fontSizeComplexScript8300);

            paragraphProperties8300.Append(paragraphStyleId8300);
            paragraphProperties8300.Append(paragraphMarkRunProperties8300);

            Run run8300 = new Run();
            RunProperties runProperties8300 = new RunProperties();
            Bold bold8301 = new Bold() { Val = false };
            FontSize fontSize8301 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript8301 = new FontSizeComplexScript() { Val = "24" };

            runProperties8300.Append(bold8301);
            runProperties8300.Append(fontSize8301);
            runProperties8300.Append(fontSizeComplexScript8301);
            Text text8300 = new Text();
            text8300.Text = "Task 10: " + PTBTaskName10;

            run8300.Append(runProperties8300);
            run8300.Append(text8300);

            paragraph8300.Append(paragraphProperties8300);
            paragraph8300.Append(run8300);

            tableCell8300.Append(tableCellProperties8300);
            tableCell8300.Append(paragraph8300);

            TableCell tableCell7600 = new TableCell();

            TableCellProperties tableCellProperties7600 = new TableCellProperties();
            TableCellWidth tableCellWidth7600 = new TableCellWidth() { Width = "1260", Type = TableWidthUnitValues.Dxa };

            tableCellProperties7600.Append(tableCellWidth7600);

            Paragraph paragraph7600 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties7600 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId7600 = new ParagraphStyleId() { Val = "NoSpacing" };

            ParagraphMarkRunProperties paragraphMarkRunProperties7600 = new ParagraphMarkRunProperties();
            Bold bold7600 = new Bold() { Val = false };
            FontSize fontSize7600 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript7600 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties7600.Append(bold7600);
            paragraphMarkRunProperties7600.Append(fontSize7600);
            paragraphMarkRunProperties7600.Append(fontSizeComplexScript7600);

            paragraphProperties7600.Append(paragraphStyleId7600);
            paragraphProperties7600.Append(paragraphMarkRunProperties7600);

            Run run7600 = new Run();

            RunProperties runProperties7600 = new RunProperties();
            Bold bold7601 = new Bold() { Val = false };
            FontSize fontSize7601 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript7601 = new FontSizeComplexScript() { Val = "24" };

            runProperties7600.Append(bold7601);
            runProperties7600.Append(fontSize7601);
            runProperties7600.Append(fontSizeComplexScript7601);
            Text text7600 = new Text();
            text7600.Text = PTBPercentComplete10 + " %";//"P10";

            run7600.Append(runProperties7600);
            run7600.Append(text7600);

            paragraph7600.Append(paragraphProperties7600);
            paragraph7600.Append(run7600);

            tableCell7600.Append(tableCellProperties7600);
            tableCell7600.Append(paragraph7600);

            TableCell tableCell9100 = new TableCell();

            TableCellProperties tableCellProperties9100 = new TableCellProperties();
            TableCellWidth tableCellWidth9100 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties9100.Append(tableCellWidth9100);

            Paragraph paragraph9100 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties9100 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId9100 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification9100 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties9100 = new ParagraphMarkRunProperties();
            Bold bold9100 = new Bold() { Val = false };
            FontSize fontSize9100 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript9100 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties9100.Append(bold9100);
            paragraphMarkRunProperties9100.Append(fontSize9100);
            paragraphMarkRunProperties9100.Append(fontSizeComplexScript9100);

            paragraphProperties9100.Append(paragraphStyleId9100);
            paragraphProperties9100.Append(justification9100);
            paragraphProperties9100.Append(paragraphMarkRunProperties9100);

            Run run9100 = new Run();

            RunProperties runProperties9100 = new RunProperties();
            Bold bold9101 = new Bold() { Val = false };
            FontSize fontSize9101 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript9101 = new FontSizeComplexScript() { Val = "24" };

            runProperties9100.Append(bold9101);
            runProperties9100.Append(fontSize9101);
            runProperties9100.Append(fontSizeComplexScript9101);
            Text text9100 = new Text();
            text9100.Text = task10startdate; //"Pd10";

            run9100.Append(runProperties9100);
            run9100.Append(text9100);

            paragraph9100.Append(paragraphProperties9100);
            paragraph9100.Append(run9100);

            tableCell9100.Append(tableCellProperties9100);
            tableCell9100.Append(paragraph9100);

            TableCell tableCell3800 = new TableCell();

            TableCellProperties tableCellProperties3800 = new TableCellProperties();
            TableCellWidth tableCellWidth3800 = new TableCellWidth() { Width = "1440", Type = TableWidthUnitValues.Dxa };

            tableCellProperties3800.Append(tableCellWidth3800);

            Paragraph paragraph3800 = new Paragraph() { RsidParagraphMarkRevision = "0038304B", RsidParagraphAddition = "000B7D63", RsidParagraphProperties = "006F15F8", RsidRunAdditionDefault = "009F12D8" };

            ParagraphProperties paragraphProperties3800 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId3800 = new ParagraphStyleId() { Val = "NoSpacing" };
            Justification justification3800 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties3800 = new ParagraphMarkRunProperties();
            Bold bold3800 = new Bold() { Val = false };
            FontSize fontSize3800 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript3800 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties3800.Append(bold3800);
            paragraphMarkRunProperties3800.Append(fontSize3800);
            paragraphMarkRunProperties3800.Append(fontSizeComplexScript3800);

            paragraphProperties3800.Append(paragraphStyleId3800);
            paragraphProperties3800.Append(justification3800);
            paragraphProperties3800.Append(paragraphMarkRunProperties3800);

            Run run3800 = new Run();
            RunProperties runProperties3800 = new RunProperties();
            Bold bold3801 = new Bold() { Val = false };
            FontSize fontSize3801 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript3801 = new FontSizeComplexScript() { Val = "24" };

            runProperties3800.Append(bold3801);
            runProperties3800.Append(fontSize3801);
            runProperties3800.Append(fontSizeComplexScript3801);
            Text text3800 = new Text();
            #region date10
            DateTime date10start = new DateTime();        //, date1act;
            DateTime date10act = new DateTime();
            Text ActualDate10 = new Text();
            if (task10actualdate != null && task10actualdate.Length >= 6)
            {
                date10act = Convert.ToDateTime(task10actualdate);

            }
            else { date10act = tqtrend; ActualDate10.Text = task10actualdate; }
            if (task10startdate != null && task10startdate.Length >= 6)
            {
                date10start = Convert.ToDateTime(task10startdate);

            }
            else { date10start = tqtrend; }

            if (!PTBPercentComplete10.Contains("100"))
            {

                int res10 = DateTime.Compare(tqtrend, date10start);

                if (PTBBehindSchedule10.Contains("Yes"))
                {
                    ActualDate10.Text = "Behind*"; TaskisLate10 = "Black";
                }
                else
                {
                    if (res10 > 0) { ActualDate10.Text = "Behind*"; TaskisLate10 = "Black"; }
                    if (res10 < 0) { ActualDate10.Text = task10actualdate; TaskisLate10 = "Black"; }
                }
            }
            else { ActualDate10.Text = task10actualdate; }
            #endregion
            Color color10 = new Color() { Val = TaskisLate10 }; //PDlate1 };
            runProperties3800.Append(color10);  //which run?
            text3800 = ActualDate10; //task7actualdate; //"Ad8";
            run3800.Append(runProperties3800);
            run3800.Append(text3800);

            paragraph3800.Append(paragraphProperties3800);
            paragraph3800.Append(run3800);
            //  paragraph93.Append(bookmarkStart1);   // ? TODO? if it causes problems remove bookmarks
            //   paragraph93.Append(bookmarkEnd1);

            tableCell3800.Append(tableCellProperties3800);
            tableCell3800.Append(paragraph3800);
            //
            tableRow11.Append(tableCell8300);
            tableRow11.Append(tableCell7600);
            tableRow11.Append(tableCell9100);
            tableRow11.Append(tableCell3800);

            /////////////////////////////////////////////////////////////////////
            table1.Append(tableProperties1);
            table1.Append(tableGrid1);
            table1.Append(tableRow1);

            if (PTBTaskName1 != null && PTBTaskName1.Length >= 8) table1.Append(tableRow2);
            if (PTBTaskName2 != null && PTBTaskName2.Length >= 8) table1.Append(tableRow3);
            if (PTBTaskName3 != null && PTBTaskName3.Length >= 8) table1.Append(tableRow4);
            if (PTBTaskName4 != null && PTBTaskName4.Length >= 8) table1.Append(tableRow5);
            if (PTBTaskName5 != null && PTBTaskName5.Length >= 8) table1.Append(tableRow6);
            if (PTBTaskName6 != null && PTBTaskName6.Length >= 8) table1.Append(tableRow7);
            if (PTBTaskName7 != null && PTBTaskName7.Length >= 8) table1.Append(tableRow8);
            if (PTBTaskName8 != null && PTBTaskName8.Length >= 8) table1.Append(tableRow9);
            if (PTBTaskName9 != null && PTBTaskName9.Length >= 8) table1.Append(tableRow10);
            if (PTBTaskName10 != null && PTBTaskName10.Length >= 8) table1.Append(tableRow11);

            SectionProperties sectionProperties1 = new SectionProperties() { RsidRPr = "00987010", RsidR = "00DA2717", RsidSect = "00470A15" };
            PageSize pageSize1 = new PageSize() { Width = (UInt32Value)12240U, Height = (UInt32Value)15840U };
            PageMargin pageMargin1 = new PageMargin() { Top = 720, Right = (UInt32Value)720U, Bottom = 720, Left = (UInt32Value)720U, Header = (UInt32Value)720U, Footer = (UInt32Value)720U, Gutter = (UInt32Value)0U };
            Columns columns1 = new Columns() { Space = "720" };
            DocGrid docGrid1 = new DocGrid() { LinePitch = 360 };

            sectionProperties1.Append(pageSize1);
            sectionProperties1.Append(pageMargin1);
            sectionProperties1.Append(columns1);
            sectionProperties1.Append(docGrid1);
            return table1;
        }
        public Table GenerateTable2()
        {
            Table table1 = new Table();

            TableProperties tableProperties1 = new TableProperties();
            TableStyle tableStyle1 = new TableStyle() { Val = "TableGrid" };
            TableWidth tableWidth1 = new TableWidth() { Width = "0", Type = TableWidthUnitValues.Auto };
            TableJustification tableJustification1 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            TableBorders tableBorders1 = new TableBorders();
            TopBorder topBorder1 = new TopBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            LeftBorder leftBorder1 = new LeftBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            BottomBorder bottomBorder1 = new BottomBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            RightBorder rightBorder1 = new RightBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            InsideHorizontalBorder insideHorizontalBorder1 = new InsideHorizontalBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            InsideVerticalBorder insideVerticalBorder1 = new InsideVerticalBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };

            tableBorders1.Append(topBorder1);
            tableBorders1.Append(leftBorder1);
            tableBorders1.Append(bottomBorder1);
            tableBorders1.Append(rightBorder1);
            tableBorders1.Append(insideHorizontalBorder1);
            tableBorders1.Append(insideVerticalBorder1);
            TableLook tableLook1 = new TableLook() { Val = "04A0", FirstRow = true, LastRow = false, FirstColumn = true, LastColumn = false, NoHorizontalBand = false, NoVerticalBand = true };

            tableProperties1.Append(tableStyle1);
            tableProperties1.Append(tableWidth1);
            tableProperties1.Append(tableJustification1);
            tableProperties1.Append(tableBorders1);
            tableProperties1.Append(tableLook1);

            TableGrid tableGrid1 = new TableGrid();
            GridColumn gridColumn1 = new GridColumn() { Width = "2337" };
            GridColumn gridColumn2 = new GridColumn() { Width = "2337" };
            GridColumn gridColumn3 = new GridColumn() { Width = "2338" };
            GridColumn gridColumn4 = new GridColumn() { Width = "2338" };

            tableGrid1.Append(gridColumn1);
            tableGrid1.Append(gridColumn2);
            tableGrid1.Append(gridColumn3);
            tableGrid1.Append(gridColumn4);

            TableRow tableRow1 = new TableRow() { RsidTableRowAddition = "00EF1E0F", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties1 = new TableRowProperties();
            TableJustification tableJustification2 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties1.Append(tableJustification2);

            TableCell tableCell1 = new TableCell();

            TableCellProperties tableCellProperties1 = new TableCellProperties();
            TableCellWidth tableCellWidth1 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders1 = new TableCellBorders();
            BottomBorder bottomBorder2 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders1.Append(bottomBorder2);

            tableCellProperties1.Append(tableCellWidth1);
            tableCellProperties1.Append(tableCellBorders1);

            Paragraph paragraph1 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId1 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties1.Append(paragraphStyleId1);
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };

            Run run1 = new Run();

            RunProperties runProp = new RunProperties(); // Create run properties.
            RunFonts runFont = new RunFonts();           // Create font
            runFont.Ascii = "Times New Roman";                     // Specify font family
            Bold bold = new Bold() { Val = true };

            FontSize size = new FontSize();
            size.Val = new StringValue("24");  // 48 half-point font size
            runProp.Append(runFont);
            runProp.Append(size);
            runProp.Append(bold);
            run1.PrependChild<RunProperties>(runProp);
            Text text1 = new Text();
            text1.Text = "FY";

            run1.Append(text1);

            paragraph1.Append(paragraphProperties1);
            paragraph1.Append(bookmarkStart1);
            paragraph1.Append(run1);

            tableCell1.Append(tableCellProperties1);
            tableCell1.Append(paragraph1);

            TableCell tableCell2 = new TableCell();

            TableCellProperties tableCellProperties2 = new TableCellProperties();
            TableCellWidth tableCellWidth2 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders2 = new TableCellBorders();
            BottomBorder bottomBorder3 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders2.Append(bottomBorder3);

            tableCellProperties2.Append(tableCellWidth2);
            tableCellProperties2.Append(tableCellBorders2);

            Paragraph paragraph2 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties2 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId2 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties2.Append(paragraphStyleId2);

            Run run2 = new Run();

            RunProperties runProp1a = new RunProperties(); // Create run properties.
            RunFonts runFont1a = new RunFonts();           // Create font
            runFont1a.Ascii = "Times New Roman";                     // Specify font family
            Bold bold1a = new Bold() { Val = true };

            FontSize size1a = new FontSize();
            size1a.Val = new StringValue("24");  // 48 half-point font size
            runProp1a.Append(runFont1a);
            runProp1a.Append(size1a);
            runProp1a.Append(bold1a);
            run2.PrependChild<RunProperties>(runProp1a);

            Text text2 = new Text();
            text2.Text = "Budgeted";

            run2.Append(text2);

            paragraph2.Append(paragraphProperties2);
            paragraph2.Append(run2);

            tableCell2.Append(tableCellProperties2);
            tableCell2.Append(paragraph2);

            TableCell tableCell3 = new TableCell();

            TableCellProperties tableCellProperties3 = new TableCellProperties();
            TableCellWidth tableCellWidth3 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders3 = new TableCellBorders();
            BottomBorder bottomBorder4 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders3.Append(bottomBorder4);

            tableCellProperties3.Append(tableCellWidth3);
            tableCellProperties3.Append(tableCellBorders3);

            Paragraph paragraph3 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties3 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId3 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties3.Append(paragraphStyleId3);

            Run run3 = new Run();


            RunProperties runProp3 = new RunProperties(); // Create run properties.
            RunFonts runFont3 = new RunFonts();           // Create font
            runFont3.Ascii = "Times New Roman";                     // Specify font family
            Bold bold3 = new Bold() { Val = true };

            FontSize size3 = new FontSize();
            size3.Val = new StringValue("24");  // 48 half-point font size
            runProp3.Append(runFont3);
            runProp3.Append(size3);
            runProp3.Append(bold3);
            run3.PrependChild<RunProperties>(runProp3);

            Text text3 = new Text();
            text3.Text = "Spent";

            run3.Append(text3);

            paragraph3.Append(paragraphProperties3);
            paragraph3.Append(run3);

            tableCell3.Append(tableCellProperties3);
            tableCell3.Append(paragraph3);

            TableCell tableCell4 = new TableCell();

            TableCellProperties tableCellProperties4 = new TableCellProperties();
            TableCellWidth tableCellWidth4 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders4 = new TableCellBorders();
            BottomBorder bottomBorder5 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders4.Append(bottomBorder5);

            tableCellProperties4.Append(tableCellWidth4);
            tableCellProperties4.Append(tableCellBorders4);

            Paragraph paragraph4 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties4 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId4 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties4.Append(paragraphStyleId4);

            Run run4 = new Run();

            RunProperties runProp4 = new RunProperties(); // Create run properties.
            RunFonts runFont4 = new RunFonts();           // Create font
            runFont4.Ascii = "Times New Roman";                     // Specify font family
            Bold bold4 = new Bold() { Val = true };

            FontSize size4 = new FontSize();
            size4.Val = new StringValue("24");  // 48 half-point font size
            runProp4.Append(runFont4);
            runProp4.Append(size4);
            runProp4.Append(bold4);
            run4.PrependChild<RunProperties>(runProp4);

            Text text4 = new Text();
            text4.Text = "Remaining";

            run4.Append(text4);

            paragraph4.Append(paragraphProperties4);
            paragraph4.Append(run4);

            tableCell4.Append(tableCellProperties4);
            tableCell4.Append(paragraph4);

            tableRow1.Append(tableRowProperties1);
            tableRow1.Append(tableCell1);
            tableRow1.Append(tableCell2);
            tableRow1.Append(tableCell3);
            tableRow1.Append(tableCell4);

            TableRow tableRow2 = new TableRow() { RsidTableRowAddition = "00EF1E0F", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties2 = new TableRowProperties();
            TableJustification tableJustification3 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties2.Append(tableJustification3);

            TableCell tableCell5 = new TableCell();

            TableCellProperties tableCellProperties5 = new TableCellProperties();
            TableCellWidth tableCellWidth5 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders5 = new TableCellBorders();
            TopBorder topBorder2 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders5.Append(topBorder2);

            tableCellProperties5.Append(tableCellWidth5);
            tableCellProperties5.Append(tableCellBorders5);

            Paragraph paragraph5 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties5 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId5 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties5.Append(paragraphStyleId5);

            Run run5 = new Run();
            Text text5 = new Text();
            text5.Text = rptFiscalYr1; //"R2c1";

            run5.Append(text5);

            paragraph5.Append(paragraphProperties5);
            paragraph5.Append(run5);

            tableCell5.Append(tableCellProperties5);
            tableCell5.Append(paragraph5);

            TableCell tableCell6 = new TableCell();

            TableCellProperties tableCellProperties6 = new TableCellProperties();
            TableCellWidth tableCellWidth6 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders6 = new TableCellBorders();
            TopBorder topBorder3 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders6.Append(topBorder3);

            tableCellProperties6.Append(tableCellWidth6);
            tableCellProperties6.Append(tableCellBorders6);

            Paragraph paragraph6 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties6 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId6 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties6.Append(paragraphStyleId6);

            Run run6 = new Run();
            Text text6 = new Text();
            text6.Text = ConvToDollar(rptbudgamt1); //"R2c2";

            run6.Append(text6);

            paragraph6.Append(paragraphProperties6);
            paragraph6.Append(run6);

            tableCell6.Append(tableCellProperties6);
            tableCell6.Append(paragraph6);

            TableCell tableCell7 = new TableCell();

            TableCellProperties tableCellProperties7 = new TableCellProperties();
            TableCellWidth tableCellWidth7 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders7 = new TableCellBorders();
            TopBorder topBorder4 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders7.Append(topBorder4);

            tableCellProperties7.Append(tableCellWidth7);
            tableCellProperties7.Append(tableCellBorders7);

            Paragraph paragraph7 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties7 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId7 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties7.Append(paragraphStyleId7);

            Run run7 = new Run();
            Text actExpend1 = new Text();
            actExpend1.Text = ConvToDollar(rptActexp1);      //rptActualExp1;//"R2c3";

            run7.Append(actExpend1);

            paragraph7.Append(paragraphProperties7);
            paragraph7.Append(run7);

            tableCell7.Append(tableCellProperties7);
            tableCell7.Append(paragraph7);

            TableCell tableCell8 = new TableCell();

            TableCellProperties tableCellProperties8 = new TableCellProperties();
            TableCellWidth tableCellWidth8 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders8 = new TableCellBorders();
            TopBorder topBorder5 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders8.Append(topBorder5);

            tableCellProperties8.Append(tableCellWidth8);
            tableCellProperties8.Append(tableCellBorders8);

            Paragraph paragraph8 = new Paragraph() { RsidParagraphAddition = "00EF1E0F", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006004F2" };

            ParagraphProperties paragraphProperties8 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId8 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties8.Append(paragraphStyleId8);

            Run run8 = new Run();
            Text rptRemain1 = new Text();
            rptRemain1.Text = rptRemaining1;//"R2c4";

            run8.Append(rptRemain1);

            paragraph8.Append(paragraphProperties8);
            paragraph8.Append(run8);

            tableCell8.Append(tableCellProperties8);
            tableCell8.Append(paragraph8);

            tableRow2.Append(tableRowProperties2);
            tableRow2.Append(tableCell5);
            tableRow2.Append(tableCell6);
            tableRow2.Append(tableCell7);
            tableRow2.Append(tableCell8);

            TableRow tableRow3 = new TableRow() { RsidTableRowAddition = "00140E6C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties3 = new TableRowProperties();
            TableJustification tableJustification4 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties3.Append(tableJustification4);

            TableCell tableCell9 = new TableCell();

            TableCellProperties tableCellProperties9 = new TableCellProperties();
            TableCellWidth tableCellWidth9 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties9.Append(tableCellWidth9);

            Paragraph paragraph9 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties9 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId9 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties9.Append(paragraphStyleId9);

            Run run9 = new Run();
            Text text9 = new Text();
            text9.Text = rptFiscalYr2; // "R3c1";

            run9.Append(text9);

            paragraph9.Append(paragraphProperties9);
            paragraph9.Append(run9);

            tableCell9.Append(tableCellProperties9);
            tableCell9.Append(paragraph9);

            TableCell tableCell10 = new TableCell();

            TableCellProperties tableCellProperties10 = new TableCellProperties();
            TableCellWidth tableCellWidth10 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties10.Append(tableCellWidth10);

            Paragraph paragraph10 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties10 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId10 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties10.Append(paragraphStyleId10);

            Run run10 = new Run();
            Text text10 = new Text();
            text10.Text = ConvToDollar(rptbudgamt2);  //"R3c2";

            run10.Append(text10);

            paragraph10.Append(paragraphProperties10);
            paragraph10.Append(run10);

            tableCell10.Append(tableCellProperties10);
            tableCell10.Append(paragraph10);

            TableCell tableCell11 = new TableCell();

            TableCellProperties tableCellProperties11 = new TableCellProperties();
            TableCellWidth tableCellWidth11 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties11.Append(tableCellWidth11);

            Paragraph paragraph11 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties11 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId11 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties11.Append(paragraphStyleId11);

            Run run11 = new Run();
            Text actExpend2 = new Text();
            actExpend2.Text = ConvToDollar(rptActexp2);  //rptActualExp2; //"R3c3";

            run11.Append(actExpend2);

            paragraph11.Append(paragraphProperties11);
            paragraph11.Append(run11);

            tableCell11.Append(tableCellProperties11);
            tableCell11.Append(paragraph11);

            TableCell tableCell12 = new TableCell();

            TableCellProperties tableCellProperties12 = new TableCellProperties();
            TableCellWidth tableCellWidth12 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties12.Append(tableCellWidth12);

            Paragraph paragraph12 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties12 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId12 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties12.Append(paragraphStyleId12);

            Run run12 = new Run();
            Text rptRemain2 = new Text();
            rptRemain2.Text = rptRemaining2; //"R3c4";

            run12.Append(rptRemain2);

            paragraph12.Append(paragraphProperties12);
            paragraph12.Append(run12);

            tableCell12.Append(tableCellProperties12);
            tableCell12.Append(paragraph12);

            tableRow3.Append(tableRowProperties3);
            tableRow3.Append(tableCell9);
            tableRow3.Append(tableCell10);
            tableRow3.Append(tableCell11);
            tableRow3.Append(tableCell12);

            TableRow tableRow4 = new TableRow() { RsidTableRowAddition = "00140E6C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties4 = new TableRowProperties();
            TableJustification tableJustification5 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties4.Append(tableJustification5);

            TableCell tableCell13 = new TableCell();

            TableCellProperties tableCellProperties13 = new TableCellProperties();
            TableCellWidth tableCellWidth13 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties13.Append(tableCellWidth13);

            Paragraph paragraph13 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties13 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId13 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties13.Append(paragraphStyleId13);

            Run run13 = new Run();
            Text text13 = new Text();
            text13.Text = rptFiscalYr3;  // "R4c1";

            run13.Append(text13);

            paragraph13.Append(paragraphProperties13);
            paragraph13.Append(run13);

            tableCell13.Append(tableCellProperties13);
            tableCell13.Append(paragraph13);

            TableCell tableCell14 = new TableCell();

            TableCellProperties tableCellProperties14 = new TableCellProperties();
            TableCellWidth tableCellWidth14 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties14.Append(tableCellWidth14);

            Paragraph paragraph14 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties14 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId14 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties14.Append(paragraphStyleId14);

            Run run14 = new Run();
            Text text14 = new Text();
            text14.Text = ConvToDollar(rptbudgamt3); //rptBudgetedAmt3;  //"R4c2";

            run14.Append(text14);

            paragraph14.Append(paragraphProperties14);
            paragraph14.Append(run14);

            tableCell14.Append(tableCellProperties14);
            tableCell14.Append(paragraph14);

            TableCell tableCell15 = new TableCell();

            TableCellProperties tableCellProperties15 = new TableCellProperties();
            TableCellWidth tableCellWidth15 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties15.Append(tableCellWidth15);

            Paragraph paragraph15 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties15 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId15 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties15.Append(paragraphStyleId15);

            Run run15 = new Run();
            Text actExpend3 = new Text();
            actExpend3.Text = ConvToDollar(rptActexp3);// rptActualExp3; //"R4c3";3

            run15.Append(actExpend3);

            paragraph15.Append(paragraphProperties15);
            paragraph15.Append(run15);

            tableCell15.Append(tableCellProperties15);
            tableCell15.Append(paragraph15);

            TableCell tableCell16 = new TableCell();

            TableCellProperties tableCellProperties16 = new TableCellProperties();
            TableCellWidth tableCellWidth16 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties16.Append(tableCellWidth16);

            Paragraph paragraph16 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties16 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId16 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties16.Append(paragraphStyleId16);

            Run run16 = new Run();
            Text rptRemain3 = new Text();
            rptRemain3.Text = rptRemaining3; //"R4c4";

            run16.Append(rptRemain3);

            paragraph16.Append(paragraphProperties16);
            paragraph16.Append(run16);

            tableCell16.Append(tableCellProperties16);
            tableCell16.Append(paragraph16);

            tableRow4.Append(tableRowProperties4);
            tableRow4.Append(tableCell13);
            tableRow4.Append(tableCell14);
            tableRow4.Append(tableCell15);
            tableRow4.Append(tableCell16);

            TableRow tableRow5 = new TableRow() { RsidTableRowAddition = "00140E6C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties5 = new TableRowProperties();
            TableJustification tableJustification6 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties5.Append(tableJustification6);

            TableCell tableCell17 = new TableCell();

            TableCellProperties tableCellProperties17 = new TableCellProperties();
            TableCellWidth tableCellWidth17 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties17.Append(tableCellWidth17);

            Paragraph paragraph17 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties17 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId17 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties17.Append(paragraphStyleId17);

            Run run17 = new Run();
            Text text17 = new Text();
            text17.Text = rptFiscalYr4;  //"R5c1";

            run17.Append(text17);

            paragraph17.Append(paragraphProperties17);
            paragraph17.Append(run17);

            tableCell17.Append(tableCellProperties17);
            tableCell17.Append(paragraph17);

            TableCell tableCell18 = new TableCell();

            TableCellProperties tableCellProperties18 = new TableCellProperties();
            TableCellWidth tableCellWidth18 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties18.Append(tableCellWidth18);

            Paragraph paragraph18 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties18 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId18 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties18.Append(paragraphStyleId18);

            Run run18 = new Run();
            Text text18 = new Text();
            text18.Text = ConvToDollar(rptbudgamt4);//"R5c2";

            run18.Append(text18);

            paragraph18.Append(paragraphProperties18);
            paragraph18.Append(run18);

            tableCell18.Append(tableCellProperties18);
            tableCell18.Append(paragraph18);

            TableCell tableCell19 = new TableCell();

            TableCellProperties tableCellProperties19 = new TableCellProperties();
            TableCellWidth tableCellWidth19 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties19.Append(tableCellWidth19);

            Paragraph paragraph19 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties19 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId19 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties19.Append(paragraphStyleId19);

            Run run19 = new Run();
            Text actExpend4 = new Text();
            actExpend4.Text = ConvToDollar(rptActexp4); //rptActualExp4;//"R5c3";

            run19.Append(actExpend4);

            paragraph19.Append(paragraphProperties19);
            paragraph19.Append(run19);

            tableCell19.Append(tableCellProperties19);
            tableCell19.Append(paragraph19);

            TableCell tableCell20 = new TableCell();

            TableCellProperties tableCellProperties20 = new TableCellProperties();
            TableCellWidth tableCellWidth20 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties20.Append(tableCellWidth20);

            Paragraph paragraph20 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties20 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId20 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties20.Append(paragraphStyleId20);

            Run run20 = new Run();
            Text rptRemain4 = new Text();
            rptRemain4.Text = rptRemaining4; //"R5c4";

            run20.Append(rptRemain4);

            paragraph20.Append(paragraphProperties20);
            paragraph20.Append(run20);

            tableCell20.Append(tableCellProperties20);
            tableCell20.Append(paragraph20);

            tableRow5.Append(tableRowProperties5);
            tableRow5.Append(tableCell17);
            tableRow5.Append(tableCell18);
            tableRow5.Append(tableCell19);
            tableRow5.Append(tableCell20);

            TableRow tableRow6 = new TableRow() { RsidTableRowAddition = "00140E6C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties6 = new TableRowProperties();
            TableJustification tableJustification7 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties6.Append(tableJustification7);

            TableCell tableCell21 = new TableCell();

            TableCellProperties tableCellProperties21 = new TableCellProperties();
            TableCellWidth tableCellWidth21 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties21.Append(tableCellWidth21);

            Paragraph paragraph21 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties21 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId21 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties21.Append(paragraphStyleId21);

            Run run21 = new Run();
            Text text21 = new Text();
            text21.Text = rptFiscalYr5;  //"R6c1";

            run21.Append(text21);

            paragraph21.Append(paragraphProperties21);
            paragraph21.Append(run21);

            tableCell21.Append(tableCellProperties21);
            tableCell21.Append(paragraph21);

            TableCell tableCell22 = new TableCell();

            TableCellProperties tableCellProperties22 = new TableCellProperties();
            TableCellWidth tableCellWidth22 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties22.Append(tableCellWidth22);

            Paragraph paragraph22 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties22 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId22 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties22.Append(paragraphStyleId22);

            Run run22 = new Run();
            Text text22 = new Text();
            text22.Text = ConvToDollar(rptbudgamt5); //"R6c2";

            run22.Append(text22);

            paragraph22.Append(paragraphProperties22);
            paragraph22.Append(run22);

            tableCell22.Append(tableCellProperties22);
            tableCell22.Append(paragraph22);

            TableCell tableCell23 = new TableCell();

            TableCellProperties tableCellProperties23 = new TableCellProperties();
            TableCellWidth tableCellWidth23 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties23.Append(tableCellWidth23);

            Paragraph paragraph23 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties23 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId23 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties23.Append(paragraphStyleId23);

            Run run23 = new Run();
            Text actExpend5 = new Text();
            actExpend5.Text = ConvToDollar(rptActexp5);  //rptActualExp5; //"R6c3";

            run23.Append(actExpend5);

            paragraph23.Append(paragraphProperties23);
            paragraph23.Append(run23);

            tableCell23.Append(tableCellProperties23);
            tableCell23.Append(paragraph23);

            TableCell tableCell24 = new TableCell();

            TableCellProperties tableCellProperties24 = new TableCellProperties();
            TableCellWidth tableCellWidth24 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties24.Append(tableCellWidth24);

            Paragraph paragraph24 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties24 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId24 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties24.Append(paragraphStyleId24);

            Run run24 = new Run();
            Text rptRemain5 = new Text();
            rptRemain5.Text = rptRemaining5; //"R6c4";

            run24.Append(rptRemain5);

            paragraph24.Append(paragraphProperties24);
            paragraph24.Append(run24);

            tableCell24.Append(tableCellProperties24);
            tableCell24.Append(paragraph24);

            tableRow6.Append(tableRowProperties6);
            tableRow6.Append(tableCell21);
            tableRow6.Append(tableCell22);
            tableRow6.Append(tableCell23);
            tableRow6.Append(tableCell24);

            TableRow tableRow7 = new TableRow() { RsidTableRowAddition = "00140E6C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties7 = new TableRowProperties();
            TableJustification tableJustification8 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties7.Append(tableJustification8);

            TableCell tableCell25 = new TableCell();

            TableCellProperties tableCellProperties25 = new TableCellProperties();
            TableCellWidth tableCellWidth25 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties25.Append(tableCellWidth25);

            Paragraph paragraph25 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties25 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId25 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties25.Append(paragraphStyleId25);

            Run run25 = new Run();
            Text text25 = new Text();
            text25.Text = rptFiscalYr6;  //"R7c1";

            run25.Append(text25);

            paragraph25.Append(paragraphProperties25);
            paragraph25.Append(run25);

            tableCell25.Append(tableCellProperties25);
            tableCell25.Append(paragraph25);

            TableCell tableCell26 = new TableCell();

            TableCellProperties tableCellProperties26 = new TableCellProperties();
            TableCellWidth tableCellWidth26 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            tableCellProperties26.Append(tableCellWidth26);

            Paragraph paragraph26 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties26 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId26 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties26.Append(paragraphStyleId26);

            Run run26 = new Run();
            Text text26 = new Text();
            text26.Text = ConvToDollar(rptbudgamt6); //"R7c2";  6

            run26.Append(text26);

            paragraph26.Append(paragraphProperties26);
            paragraph26.Append(run26);

            tableCell26.Append(tableCellProperties26);
            tableCell26.Append(paragraph26);

            TableCell tableCell27 = new TableCell();

            TableCellProperties tableCellProperties27 = new TableCellProperties();
            TableCellWidth tableCellWidth27 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties27.Append(tableCellWidth27);

            Paragraph paragraph27 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties27 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId27 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties27.Append(paragraphStyleId27);

            Run run27 = new Run();
            Text actExpend6 = new Text();
            actExpend6.Text = ConvToDollar(rptActexp6);//rptActualExp6;//"R7c3";

            run27.Append(actExpend6);

            paragraph27.Append(paragraphProperties27);
            paragraph27.Append(run27);

            tableCell27.Append(tableCellProperties27);
            tableCell27.Append(paragraph27);

            TableCell tableCell28 = new TableCell();

            TableCellProperties tableCellProperties28 = new TableCellProperties();
            TableCellWidth tableCellWidth28 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            tableCellProperties28.Append(tableCellWidth28);

            Paragraph paragraph28 = new Paragraph() { RsidParagraphAddition = "00140E6C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "00140E6C" };

            ParagraphProperties paragraphProperties28 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId28 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties28.Append(paragraphStyleId28);

            Run run28 = new Run();
            Text rptRemain6 = new Text();
            rptRemain6.Text = rptRemaining6;//"R7c4";

            run28.Append(rptRemain6);

            paragraph28.Append(paragraphProperties28);
            paragraph28.Append(run28);

            tableCell28.Append(tableCellProperties28);
            tableCell28.Append(paragraph28);

            tableRow7.Append(tableRowProperties7);
            tableRow7.Append(tableCell25);
            tableRow7.Append(tableCell26);
            tableRow7.Append(tableCell27);
            tableRow7.Append(tableCell28);

            TableRow tableRow8 = new TableRow() { RsidTableRowAddition = "006F457C", RsidTableRowProperties = "006F457C" };

            TableRowProperties tableRowProperties8 = new TableRowProperties();
            TableJustification tableJustification9 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties8.Append(tableJustification9);

            TableCell tableCell29 = new TableCell();

            TableCellProperties tableCellProperties29 = new TableCellProperties();
            TableCellWidth tableCellWidth29 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };
            ///
            TableCellBorders tableCellBorders9 = new TableCellBorders();
            BottomBorder bottomBorder6 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders9.Append(bottomBorder6);
            ///
            tableCellProperties29.Append(tableCellWidth29);
            tableCellProperties29.Append(tableCellBorders9);


            Paragraph paragraph29 = new Paragraph() { RsidParagraphAddition = "006F457C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006F457C" };

            ParagraphProperties paragraphProperties29 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId29 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties29.Append(paragraphStyleId29);

            Run run29 = new Run();
            Text text29 = new Text();
            text29.Text = rptFiscalYr7;  //"R8c1";

            run29.Append(text29);

            paragraph29.Append(paragraphProperties29);
            paragraph29.Append(run29);

            tableCell29.Append(tableCellProperties29);
            tableCell29.Append(paragraph29);

            TableCell tableCell30 = new TableCell();

            TableCellProperties tableCellProperties30 = new TableCellProperties();
            TableCellWidth tableCellWidth30 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };
            TableCellBorders tableCellBorders10 = new TableCellBorders();
            BottomBorder bottomBorder7 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders10.Append(bottomBorder7);

            tableCellProperties30.Append(tableCellWidth30);
            tableCellProperties30.Append(tableCellBorders10);


            Paragraph paragraph30 = new Paragraph() { RsidParagraphAddition = "006F457C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006F457C" };

            ParagraphProperties paragraphProperties30 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId30 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties30.Append(paragraphStyleId30);

            Run run30 = new Run();
            Text text30 = new Text();
            text30.Text = ConvToDollar(rptbudgamt7); //"R8c2";7

            run30.Append(text30);

            paragraph30.Append(paragraphProperties30);
            paragraph30.Append(run30);

            tableCell30.Append(tableCellProperties30);
            tableCell30.Append(paragraph30);

            TableCell tableCell31 = new TableCell();

            TableCellProperties tableCellProperties31 = new TableCellProperties();
            TableCellWidth tableCellWidth31 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };


            TableCellBorders tableCellBorders11 = new TableCellBorders();
            BottomBorder bottomBorder8 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders11.Append(bottomBorder8);
            tableCellProperties31.Append(tableCellWidth31);
            tableCellProperties31.Append(tableCellBorders11);

            Paragraph paragraph31 = new Paragraph() { RsidParagraphAddition = "006F457C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006F457C" };

            ParagraphProperties paragraphProperties31 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId31 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties31.Append(paragraphStyleId31);

            Run run31 = new Run();
            Text actExpend7 = new Text();
            actExpend7.Text = ConvToDollar(rptActexp7); // rptActualExp7; //"R8c3";

            run31.Append(actExpend7);

            paragraph31.Append(paragraphProperties31);
            paragraph31.Append(run31);

            tableCell31.Append(tableCellProperties31);
            tableCell31.Append(paragraph31);

            TableCell tableCell32 = new TableCell();

            TableCellProperties tableCellProperties32 = new TableCellProperties();
            TableCellWidth tableCellWidth32 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };
            TableCellBorders tableCellBorders12 = new TableCellBorders();
            BottomBorder bottomBorder9 = new BottomBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders12.Append(bottomBorder9);
            tableCellProperties32.Append(tableCellWidth32);
            tableCellProperties32.Append(tableCellBorders12);
            Paragraph paragraph32 = new Paragraph() { RsidParagraphAddition = "006F457C", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "006F457C" };

            ParagraphProperties paragraphProperties32 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId32 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties32.Append(paragraphStyleId32);

            Run run32 = new Run();
            Text rptRemain7 = new Text();
            rptRemain7.Text = rptRemaining7;//"R8c4";

            run32.Append(rptRemain7);

            paragraph32.Append(paragraphProperties32);
            paragraph32.Append(run32);

            tableCell32.Append(tableCellProperties32);
            tableCell32.Append(paragraph32);

            tableRow8.Append(tableRowProperties8);
            tableRow8.Append(tableCell29);
            tableRow8.Append(tableCell30);
            tableRow8.Append(tableCell31);
            tableRow8.Append(tableCell32);
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };
            //


            TableRow tableRow9 = new TableRow() { RsidTableRowAddition = "0043192A", RsidTableRowProperties = "0043192A" };

            TableRowProperties tableRowProperties9 = new TableRowProperties();
            TableJustification tableJustification10 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties9.Append(tableJustification10);

            TableCell tableCell33 = new TableCell();

            TableCellProperties tableCellProperties33 = new TableCellProperties();
            TableCellWidth tableCellWidth33 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders13 = new TableCellBorders();
            TopBorder topBorder6 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders13.Append(topBorder6);
            Shading shading34 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DEEAF6", ThemeFill = ThemeColorValues.Accent1, ThemeFillTint = "33" };

            tableCellProperties33.Append(tableCellWidth33);
            tableCellProperties33.Append(tableCellBorders13);
            tableCellProperties33.Append(shading34);

            Paragraph paragraph33 = new Paragraph() { RsidParagraphAddition = "0043192A", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "0043192A" };

            ParagraphProperties paragraphProperties33 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId33 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties33.Append(paragraphStyleId33);

            Run run33 = new Run();
            Text text33 = new Text();
            text33.Text = "TOTAL";  //r9c1

            run33.Append(text33);

            paragraph33.Append(paragraphProperties33);
            paragraph33.Append(run33);

            tableCell33.Append(tableCellProperties33);
            tableCell33.Append(paragraph33);

            TableCell tableCell34 = new TableCell();

            TableCellProperties tableCellProperties34 = new TableCellProperties();
            TableCellWidth tableCellWidth34 = new TableCellWidth() { Width = "2337", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders14 = new TableCellBorders();
            TopBorder topBorder7 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders14.Append(topBorder7);
            Shading shading35 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DEEAF6", ThemeFill = ThemeColorValues.Accent1, ThemeFillTint = "33" };

            tableCellProperties34.Append(tableCellWidth34);
            tableCellProperties34.Append(tableCellBorders14);
            tableCellProperties34.Append(shading35);

            Paragraph paragraph34 = new Paragraph() { RsidParagraphAddition = "0043192A", RsidParagraphProperties = "0043192A", RsidRunAdditionDefault = "0043192A" };

            ParagraphProperties paragraphProperties34 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId34 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties34.Append(paragraphStyleId34);

            Run run34 = new Run();
            Text text34 = new Text();
            text34.Text = ConvToDollar(rptTotal1); //r9c2

            run34.Append(text34);

            paragraph34.Append(paragraphProperties34);
            paragraph34.Append(run34);

            tableCell34.Append(tableCellProperties34);
            tableCell34.Append(paragraph34);

            TableCell tableCell35 = new TableCell();

            TableCellProperties tableCellProperties35 = new TableCellProperties();
            TableCellWidth tableCellWidth35 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders15 = new TableCellBorders();
            TopBorder topBorder8 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders15.Append(topBorder8);
            Shading shading36 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DEEAF6", ThemeFill = ThemeColorValues.Accent1, ThemeFillTint = "33" };

            tableCellProperties35.Append(tableCellWidth35);
            tableCellProperties35.Append(tableCellBorders15);
            tableCellProperties35.Append(shading36);

            Paragraph paragraph35 = new Paragraph() { RsidParagraphAddition = "0043192A", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "0043192A" };

            ParagraphProperties paragraphProperties35 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId35 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties35.Append(paragraphStyleId35);

            Run run35 = new Run();
            Text text35 = new Text();
            text35.Text = rptTotalSpent; //"R9c3";

            run35.Append(text35);

            paragraph35.Append(paragraphProperties35);
            paragraph35.Append(run35);

            tableCell35.Append(tableCellProperties35);
            tableCell35.Append(paragraph35);

            TableCell tableCell36 = new TableCell();

            TableCellProperties tableCellProperties36 = new TableCellProperties();
            TableCellWidth tableCellWidth36 = new TableCellWidth() { Width = "2338", Type = TableWidthUnitValues.Dxa };

            TableCellBorders tableCellBorders16 = new TableCellBorders();
            TopBorder topBorder9 = new TopBorder() { Val = BorderValues.Single, Color = "auto", Size = (UInt32Value)4U, Space = (UInt32Value)0U };

            tableCellBorders16.Append(topBorder9);
            Shading shading37 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DEEAF6", ThemeFill = ThemeColorValues.Accent1, ThemeFillTint = "33" };

            tableCellProperties36.Append(tableCellWidth36);
            tableCellProperties36.Append(tableCellBorders16);
            tableCellProperties36.Append(shading37);

            Paragraph paragraph36 = new Paragraph() { RsidParagraphAddition = "0043192A", RsidParagraphProperties = "00B279B8", RsidRunAdditionDefault = "0043192A" };

            ParagraphProperties paragraphProperties36 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId36 = new ParagraphStyleId() { Val = "RPTS" };

            paragraphProperties36.Append(paragraphStyleId36);

            Run run36 = new Run();
            Text text36 = new Text();
            text36.Text = rptTotalRemaining; //"R9c4";

            run36.Append(text36);
            //BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            //BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            paragraph36.Append(paragraphProperties36);
            paragraph36.Append(run36);
            //   paragraph36.Append(bookmarkStart1);
            paragraph36.Append(bookmarkEnd1);

            tableCell36.Append(tableCellProperties36);
            tableCell36.Append(paragraph36);

            tableRow9.Append(tableRowProperties9);
            tableRow9.Append(tableCell33);
            tableRow9.Append(tableCell34);
            tableRow9.Append(tableCell35);
            tableRow9.Append(tableCell36);


            //
            table1.Append(tableProperties1);
            table1.Append(tableGrid1);
            //tableRow1 has the column labels so always write it
            table1.Append(tableRow1);

            if (rptFiscalYr1 != null && rptFiscalYr1.Length >= 4)
            { table1.Append(tableRow2); }

            if (rptFiscalYr2 != null && rptFiscalYr2.Length >= 4)
            { table1.Append(tableRow3); }
            if (rptFiscalYr3 != null && rptFiscalYr3.Length >= 4)
            { table1.Append(tableRow4); }
            if (rptFiscalYr4 != null && rptFiscalYr4.Length >= 4)
            { table1.Append(tableRow5); }
            if (rptFiscalYr5 != null && rptFiscalYr5.Length >= 4)
            { table1.Append(tableRow6); }
            if (rptFiscalYr6 != null && rptFiscalYr6.Length >= 4)
            { table1.Append(tableRow7); }
            if (rptFiscalYr7 != null && rptFiscalYr7.Length >= 4)
            { table1.Append(tableRow8); }

            //added
            table1.Append(tableRow9);

            //this part was part of the structure so leave it
            // table1.Append(bookmarkEnd1);
            Paragraph paragraph37 = new Paragraph() { RsidParagraphAddition = "00B53D27", RsidRunAdditionDefault = "00B53D27" };
            //

            ParagraphProperties paragraphProperties37 = new ParagraphProperties();
            //Shading shading38 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "DBDBDB", ThemeFill = ThemeColorValues.Accent3, ThemeFillTint = "66" };

            // paragraphProperties37.Append(shading38);
            paragraph37.Append(paragraphProperties37);
            ///
            SectionProperties sectionProperties1 = new SectionProperties() { RsidR = "00B53D27" };
            PageSize pageSize1 = new PageSize() { Width = (UInt32Value)12240U, Height = (UInt32Value)15840U };
            PageMargin pageMargin1 = new PageMargin() { Top = 1440, Right = (UInt32Value)1440U, Bottom = 1440, Left = (UInt32Value)1440U, Header = (UInt32Value)720U, Footer = (UInt32Value)720U, Gutter = (UInt32Value)0U };
            Columns columns1 = new Columns() { Space = "720" };
            DocGrid docGrid1 = new DocGrid() { LinePitch = 360 };

            sectionProperties1.Append(pageSize1);
            sectionProperties1.Append(pageMargin1);
            sectionProperties1.Append(columns1);
            sectionProperties1.Append(docGrid1);
            return table1;
        }
        public Table GenerateTable3()
        {
            Table table1 = new Table();

            TableProperties tableProperties1 = new TableProperties();
            TableStyle tableStyle1 = new TableStyle() { Val = "TableGrid" };
            TableWidth tableWidth1 = new TableWidth() { Width = "0", Type = TableWidthUnitValues.Auto };
            TableJustification tableJustification1 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            TableBorders tableBorders1 = new TableBorders();
            TopBorder topBorder1 = new TopBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            LeftBorder leftBorder1 = new LeftBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            BottomBorder bottomBorder1 = new BottomBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            RightBorder rightBorder1 = new RightBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            InsideHorizontalBorder insideHorizontalBorder1 = new InsideHorizontalBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };
            InsideVerticalBorder insideVerticalBorder1 = new InsideVerticalBorder() { Val = BorderValues.None, Color = "auto", Size = (UInt32Value)0U, Space = (UInt32Value)0U };

            tableBorders1.Append(topBorder1);
            tableBorders1.Append(leftBorder1);
            tableBorders1.Append(bottomBorder1);
            tableBorders1.Append(rightBorder1);
            tableBorders1.Append(insideHorizontalBorder1);
            tableBorders1.Append(insideVerticalBorder1);
            TableLook tableLook1 = new TableLook() { Val = "04A0", FirstRow = true, LastRow = false, FirstColumn = true, LastColumn = false, NoHorizontalBand = false, NoVerticalBand = true };

            tableProperties1.Append(tableStyle1);
            tableProperties1.Append(tableWidth1);
            tableProperties1.Append(tableJustification1);
            tableProperties1.Append(tableBorders1);
            tableProperties1.Append(tableLook1);

            TableGrid tableGrid1 = new TableGrid();
            GridColumn gridColumn1 = new GridColumn() { Width = "9350" };

            tableGrid1.Append(gridColumn1);

            TableRow tableRow1 = new TableRow() { RsidTableRowAddition = "000007B4", RsidTableRowProperties = "00E94F01" };

            TableRowProperties tableRowProperties1 = new TableRowProperties();
            TableJustification tableJustification2 = new TableJustification() { Val = TableRowAlignmentValues.Center };

            tableRowProperties1.Append(tableJustification2);

            TableCell tableCell1 = new TableCell();

            TableCellProperties tableCellProperties1 = new TableCellProperties();
            TableCellWidth tableCellWidth1 = new TableCellWidth() { Width = "9350", Type = TableWidthUnitValues.Dxa };

            tableCellProperties1.Append(tableCellWidth1);

            Paragraph paragraph1 = new Paragraph() { RsidParagraphAddition = "000007B4", RsidParagraphProperties = "000007B4", RsidRunAdditionDefault = "000007B4" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            Justification justification1 = new Justification() { Val = JustificationValues.Center };

            paragraphProperties1.Append(justification1);
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };

            Run run1 = new Run() { RsidRunProperties = "000007B4" };

            RunProperties runProperties1 = new RunProperties();
            RunFonts runFonts1 = new RunFonts() { Ascii = "Times New Roman", HighAnsi = "Times New Roman", EastAsia = "Calibri", ComplexScript = "Times New Roman" };
            Bold bold1 = new Bold();
            FontSize fontSize1 = new FontSize() { Val = "36" };

            runProperties1.Append(runFonts1);
            runProperties1.Append(bold1);
            runProperties1.Append(fontSize1);
            Text text1 = new Text();
            text1.Text = "Billed this Quarter - " + ConvToDollar(billedthisqtr);

            run1.Append(runProperties1);
            run1.Append(text1);

            paragraph1.Append(paragraphProperties1);
            paragraph1.Append(bookmarkStart1);
            paragraph1.Append(run1);

            tableCell1.Append(tableCellProperties1);
            tableCell1.Append(paragraph1);

            tableRow1.Append(tableRowProperties1);
            tableRow1.Append(tableCell1);
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            table1.Append(tableProperties1);
            table1.Append(tableGrid1);
            table1.Append(tableRow1);
            table1.Append(bookmarkEnd1);
            Paragraph paragraph2 = new Paragraph() { RsidParagraphAddition = "00B53D27", RsidRunAdditionDefault = "00B53D27" };

            SectionProperties sectionProperties1 = new SectionProperties() { RsidR = "00B53D27" };
            PageSize pageSize1 = new PageSize() { Width = (UInt32Value)12240U, Height = (UInt32Value)15840U };
            PageMargin pageMargin1 = new PageMargin() { Top = 1440, Right = (UInt32Value)1440U, Bottom = 1440, Left = (UInt32Value)1440U, Header = (UInt32Value)720U, Footer = (UInt32Value)720U, Gutter = (UInt32Value)0U };
            Columns columns1 = new Columns() { Space = "720" };
            DocGrid docGrid1 = new DocGrid() { LinePitch = 360 };

            sectionProperties1.Append(pageSize1);
            sectionProperties1.Append(pageMargin1);
            sectionProperties1.Append(columns1);
            sectionProperties1.Append(docGrid1);
            return table1;

        }
        public SdtBlock GenerateSdtBlock()
        {
            SdtBlock sdtBlock1 = new SdtBlock();

            SdtProperties sdtProperties1 = new SdtProperties();
            SdtId sdtId1 = new SdtId() { Val = -206335861 };

            SdtPlaceholder sdtPlaceholder1 = new SdtPlaceholder();
            DocPartReference docPartReference1 = new DocPartReference() { Val = "DefaultPlaceholder_1081868574" };
            Style style = new Style()
            {
                Type = StyleValues.Paragraph,
                // StyleId = styleid,
                CustomStyle = true
            };
            // StyleName styleName1 = new StyleName() { Val = stylename };
            BasedOn basedOn1 = new BasedOn() { Val = "Style1" };
            NextParagraphStyle nextParagraphStyle1 = new NextParagraphStyle() { Val = "Style1" };
            style.Append(nextParagraphStyle1);
            style.Append(basedOn1);

            sdtPlaceholder1.Append(docPartReference1);
            sdtProperties1.Append(sdtId1);
            sdtProperties1.Append(sdtPlaceholder1);

            SdtContentBlock sdtContentBlock1 = new SdtContentBlock();

            Paragraph paragraph1 = new Paragraph() { RsidParagraphAddition = "00816E2A", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId1 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties1 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference1 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId1 = new NumberingId() { Val = 1 };
            //NumberingFormat numberingformat = new NumberingFormat() { Val = 1 };

            numberingProperties1.Append(numberingLevelReference1);
            numberingProperties1.Append(numberingId1);
            Indentation indentation1 = new Indentation() { LeftChars = 50 };

            paragraphProperties1.Append(paragraphStyleId1);
            paragraphProperties1.Append(numberingProperties1);
            paragraphProperties1.Append(indentation1);
            //paragraphProperties1.Append(style);

            Run run1 = new Run();
            Text text1 = new Text();
            if (projectmilestone1.Length >= 3)
            {
                text1.Text = projectmilestone1;
            }
            else text1.Text = " ";
            // run1.Append(new Break());

            RunProperties runProp = new RunProperties(); // Create run properties.
            RunFonts runFont = new RunFonts();           // Create font
            runFont.Ascii = "Times New Roman";                     // Specify font family
            Bold bold = new Bold() { Val = false };

            FontSize size = new FontSize();
            size.Val = new StringValue("24");  // 48 half-point font size
            runProp.Append(runFont);
            runProp.Append(size);
            runProp.Append(bold);

            run1.PrependChild<RunProperties>(runProp);
            run1.Append(text1);
            paragraph1.Append(paragraphProperties1);
            paragraph1.Append(run1);
            Paragraph paragraph2 = new Paragraph() { RsidParagraphAddition = "00816E2A", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties2 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId2 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties2 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference2 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId2 = new NumberingId() { Val = 1 };

            numberingProperties2.Append(numberingLevelReference2);
            numberingProperties2.Append(numberingId2);
            Indentation indentation2 = new Indentation() { LeftChars = 50 };

            paragraphProperties2.Append(paragraphStyleId2);
            paragraphProperties2.Append(numberingProperties2);
            paragraphProperties2.Append(indentation2);

            Run run2 = new Run();
            Text text2 = new Text();
            if (projectmilestone2.Length >= 3)
            {
                text2.Text = projectmilestone2;
            }
            else text2.Text = " ";



            run2.Append(text2);
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            paragraph2.Append(paragraphProperties2);
            paragraph2.Append(run2);
            paragraph2.Append(bookmarkStart1);
            paragraph2.Append(bookmarkEnd1);
            /////
            Paragraph paragraph3 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties3 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId3 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties3 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference3 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId3 = new NumberingId() { Val = 1 };

            numberingProperties3.Append(numberingLevelReference3);
            numberingProperties3.Append(numberingId3);
            Indentation indentation3 = new Indentation() { LeftChars = 50 };

            paragraphProperties3.Append(paragraphStyleId3);
            paragraphProperties3.Append(numberingProperties3);
            paragraphProperties3.Append(indentation3);

            Run run3 = new Run();
            Text text3 = new Text();
            if (projectmilestone3.Length >= 3)
            {
                text3.Text = projectmilestone3;
            }
            else text3.Text = " ";


            run3.Append(text3);

            paragraph3.Append(paragraphProperties3);
            paragraph3.Append(run3);
            ////
            Paragraph paragraph4 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties4 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId4 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties4 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference4 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId4 = new NumberingId() { Val = 1 };

            numberingProperties4.Append(numberingLevelReference4);
            numberingProperties4.Append(numberingId4);
            Indentation indentation4 = new Indentation() { LeftChars = 50 };

            paragraphProperties4.Append(paragraphStyleId4);
            paragraphProperties4.Append(numberingProperties4);
            paragraphProperties4.Append(indentation4);

            Run run4 = new Run();
            Text text4 = new Text();
            if (projectmilestone4.Length >= 3)
            {
                text4.Text = projectmilestone4;
            }
            else text4.Text = " ";
            run4.Append(text4);

            paragraph4.Append(paragraphProperties4);
            paragraph4.Append(run4);
            ////
            Paragraph paragraph5 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties5 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId5 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties5 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference5 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId5 = new NumberingId() { Val = 1 };

            numberingProperties5.Append(numberingLevelReference5);
            numberingProperties5.Append(numberingId5);
            Indentation indentation5 = new Indentation() { LeftChars = 50 };

            paragraphProperties5.Append(paragraphStyleId5);
            paragraphProperties5.Append(numberingProperties5);
            paragraphProperties5.Append(indentation5);

            Run run5 = new Run();
            Text text5 = new Text();
            if (projectmilestone5.Length >= 3)
            {
                text5.Text = projectmilestone5;
            }
            else text5.Text = " ";
            run5.Append(text5);
            paragraph5.Append(paragraphProperties5);
            paragraph5.Append(run5);
            /////

            Paragraph paragraph6 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties6 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId6 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties6 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference6 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId6 = new NumberingId() { Val = 1 };

            numberingProperties6.Append(numberingLevelReference6);
            numberingProperties6.Append(numberingId6);
            Indentation indentation6 = new Indentation() { LeftChars = 50 };

            paragraphProperties6.Append(paragraphStyleId6);
            paragraphProperties6.Append(numberingProperties6);
            paragraphProperties6.Append(indentation6);

            Run run6 = new Run();
            Text text6 = new Text();
            if (projectmilestone6.Length >= 3)
            {
                text6.Text = projectmilestone6;
            }
            else text6.Text = " ";

            run6.Append(text6);

            paragraph6.Append(paragraphProperties6);
            paragraph6.Append(run6);

            ////
            Paragraph paragraph7 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };
            ParagraphProperties paragraphProperties7 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId7 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties7 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference7 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId7 = new NumberingId() { Val = 1 };

            numberingProperties7.Append(numberingLevelReference7);
            numberingProperties7.Append(numberingId7);
            Indentation indentation7 = new Indentation() { LeftChars = 50 };

            paragraphProperties7.Append(paragraphStyleId7);
            paragraphProperties7.Append(numberingProperties7);
            paragraphProperties7.Append(indentation7);

            Run run7 = new Run();
            Text text7 = new Text();
            if (projectmilestone7.Length >= 3)
            {
                text7.Text = projectmilestone7;
            }
            else text7.Text = " ";
            run7.Append(text7);

            paragraph7.Append(paragraphProperties7);
            paragraph7.Append(run7);

            ////
            Paragraph paragraph8 = new Paragraph() { RsidParagraphAddition = "00546790", RsidParagraphProperties = "00816E2A", RsidRunAdditionDefault = "00816E2A" };

            ParagraphProperties paragraphProperties8 = new ParagraphProperties();
            ParagraphStyleId paragraphStyleId8 = new ParagraphStyleId() { Val = "ListParagraph" };

            NumberingProperties numberingProperties8 = new NumberingProperties();
            NumberingLevelReference numberingLevelReference8 = new NumberingLevelReference() { Val = 2 };
            NumberingId numberingId8 = new NumberingId() { Val = 1 };

            numberingProperties8.Append(numberingLevelReference8);
            numberingProperties8.Append(numberingId8);
            Indentation indentation8 = new Indentation() { LeftChars = 50 };

            paragraphProperties8.Append(paragraphStyleId8);
            paragraphProperties8.Append(numberingProperties8);
            paragraphProperties8.Append(indentation8);

            Run run8 = new Run();
            Text text8 = new Text();
            if (projectmilestone8.Length >= 3)
            {
                text8.Text = projectmilestone8;
            }
            else text8.Text = " ";

            run8.Append(text8);
            paragraph8.Append(paragraphProperties8);
            paragraph8.Append(run8);
            ////
            if (projectmilestone1.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph1);
            }
            if (projectmilestone2.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph2);
            }
            if (projectmilestone3.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph3);
            }
            if (projectmilestone4.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph4);
            }
            if (projectmilestone5.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph5);
            }
            if (projectmilestone6.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph6);
            }
            if (projectmilestone7.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph7);
            }
            if (projectmilestone8.Length >= 7)
            {
                sdtContentBlock1.Append(paragraph8);
            }

            // sdtBlock1.Append(new Break()); //?
            sdtBlock1.Append(sdtProperties1);
            sdtBlock1.Append(sdtContentBlock1);
            return sdtBlock1;
        }

        public Table GenerateTableFeb24()
        {
            // All variables used within this section get defined here.
            //var x = DateTime.Now;


            //DateTime tqtrend = new DateTime();
            //tqtrend = Convert.ToDateTime(quarterending);

            DateTime tqtrend = new DateTime();
            // tqtrend = Convert.ToDateTime(quarterending);
            if (DateTime.TryParse(quarterending, out tqtrend)) { }


            var x = tqtrend;

            var fy = x.Year.ToString();
            if (x.Month > 6)
            {
                fy = (x.Year + 1).ToString();
            }

            if (PBFiscalYr1.Contains(fy))
            {
                Shading1 = true;
                Shading2 = false;
                Shading3 = false;
                Shading4 = false;
                Shading5 = false;
                Shading6 = false;
                Shading7 = false;
            }

            if (PBFiscalYr2.Contains(fy))
            {
                Shading1 = false;
                Shading2 = true;
                Shading3 = false;
                Shading4 = false;
                Shading5 = false;
                Shading6 = false;
                Shading7 = false;
            }

            if (PBFiscalYr3.Contains(fy))
            {
                Shading1 = false;
                Shading2 = false;
                Shading3 = true;
                Shading4 = false;
                Shading5 = false;
                Shading6 = false;
                Shading7 = false;
            }

            if (PBFiscalYr4.Contains(fy))
            {
                Shading1 = false;
                Shading2 = false;
                Shading3 = false;
                Shading4 = true;
                Shading5 = false;
                Shading6 = false;
                Shading7 = false;
            }

            if (PBFiscalYr5.Contains(fy))
            {
                Shading1 = false;
                Shading2 = false;
                Shading3 = false;
                Shading4 = false;
                Shading5 = true;
                Shading6 = false;
                Shading7 = false;
            }

            if (PBFiscalYr6.Contains(fy))
            {
                Shading1 = false;
                Shading2 = false;
                Shading3 = false;
                Shading4 = false;
                Shading5 = false;
                Shading6 = true;
                Shading7 = false;
            }

            if (PBFiscalYr7.Contains(fy))
            {
                Shading1 = false;
                Shading2 = false;
                Shading3 = false;
                Shading4 = false;
                Shading5 = false;
                Shading6 = false;
                Shading7 = true;
            }

            double Bybud1v = Convert.ToDouble(rptBudgetedAmt1);
            double Bybud2v = Convert.ToDouble(rptBudgetedAmt2);
            double Bybud3v = Convert.ToDouble(rptBudgetedAmt3);
            double Bybud4v = Convert.ToDouble(rptBudgetedAmt4);
            double Bybud5v = Convert.ToDouble(rptBudgetedAmt5);
            double Bybud6v = Convert.ToDouble(rptBudgetedAmt6);
            double Bybud7v = Convert.ToDouble(rptBudgetedAmt7);

            double Fyspent1v = Convert.ToDouble(rptActualExp1);
            double Fyspent2v = Convert.ToDouble(rptActualExp2);
            double Fyspent3v = Convert.ToDouble(rptActualExp3);
            double Fyspent4v = Convert.ToDouble(rptActualExp4);
            double Fyspent5v = Convert.ToDouble(rptActualExp5);
            double Fyspent6v = Convert.ToDouble(rptActualExp6);
            double Fyspent7v = Convert.ToDouble(rptActualExp7);

            double Cumbud1v = Bybud1v;
            double Cumbud2v = Bybud1v + Bybud2v;
            double Cumbud3v = Bybud1v + Bybud2v + Bybud3v;
            double Cumbud4v = Bybud1v + Bybud2v + Bybud3v + Bybud4v;
            double Cumbud5v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v;
            double Cumbud6v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v + Bybud6v;
            double Cumbud7v = Bybud1v + Bybud2v + Bybud3v + Bybud4v + Bybud5v + Bybud6v + Bybud7v;

            double Cumspent1v = Fyspent1v;
            double Cumspent2v = Fyspent1v + Fyspent2v;
            double Cumspent3v = Fyspent1v + Fyspent2v + Fyspent3v;
            double Cumspent4v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v;
            double Cumspent5v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v;
            double Cumspent6v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v + Fyspent6v;
            double Cumspent7v = Fyspent1v + Fyspent2v + Fyspent3v + Fyspent4v + Fyspent5v + Fyspent6v + Fyspent7v;

            double Cumbal1v = Cumbud1v - Cumspent1v;
            double Cumbal2v = Cumbud2v - Cumspent2v;
            double Cumbal3v = Cumbud3v - Cumspent3v;
            double Cumbal4v = Cumbud4v - Cumspent4v;
            double Cumbal5v = Cumbud5v - Cumspent5v;
            double Cumbal6v = Cumbud6v - Cumspent6v;
            double Cumbal7v = Cumbud7v - Cumspent7v;

            string Fy1 = PBFiscalYr1;
            string Fy2 = PBFiscalYr2;
            string Fy3 = PBFiscalYr3;
            string Fy4 = PBFiscalYr4;
            string Fy5 = PBFiscalYr5;
            string Fy6 = PBFiscalYr6;
            string Fy7 = PBFiscalYr7;

            string Bybud1 = Bybud1v.ToString("C");
            string Bybud2 = Bybud2v.ToString("C");
            string Bybud3 = Bybud3v.ToString("C");
            string Bybud4 = Bybud4v.ToString("C");
            string Bybud5 = Bybud5v.ToString("C");
            string Bybud6 = Bybud6v.ToString("C");
            string Bybud7 = Bybud7v.ToString("C");

            string Fyspent1 = Fyspent1v.ToString("C");
            string Fyspent2 = Fyspent2v.ToString("C");
            string Fyspent3 = Fyspent3v.ToString("C");
            string Fyspent4 = Fyspent4v.ToString("C");
            string Fyspent5 = Fyspent5v.ToString("C");
            string Fyspent6 = Fyspent6v.ToString("C");
            string Fyspent7 = Fyspent7v.ToString("C");

            string Cumbud1 = Cumbud1v.ToString("C");
            string Cumbud2 = Cumbud2v.ToString("C");
            string Cumbud3 = Cumbud3v.ToString("C");
            string Cumbud4 = Cumbud4v.ToString("C");
            string Cumbud5 = Cumbud5v.ToString("C");
            string Cumbud6 = Cumbud6v.ToString("C");
            string Cumbud7 = Cumbud7v.ToString("C");

            string Cumspent1 = Cumspent1v.ToString("C");
            string Cumspent2 = Cumspent2v.ToString("C");
            string Cumspent3 = Cumspent3v.ToString("C");
            string Cumspent4 = Cumspent4v.ToString("C");
            string Cumspent5 = Cumspent5v.ToString("C");
            string Cumspent6 = Cumspent6v.ToString("C");
            string Cumspent7 = Cumspent7v.ToString("C");

            string Cumbal1 = Cumbal1v.ToString("C");
            string Cumbal2 = Cumbal2v.ToString("C");
            string Cumbal3 = Cumbal3v.ToString("C");
            string Cumbal4 = Cumbal4v.ToString("C");
            string Cumbal5 = Cumbal5v.ToString("C");
            string Cumbal6 = Cumbal6v.ToString("C");
            string Cumbal7 = Cumbal7v.ToString("C");

            //   Body body1 = new Body();

            Table table1 = new Table();

            TableProperties tableProperties1 = new TableProperties();
            TableStyle tableStyle1 = new TableStyle() { Val = "TableGrid" };
            //TablePositionProperties tablePositionProperties1 = new TablePositionProperties() { LeftFromText = 187, RightFromText = 187, TablePositionXAlignment = HorizontalAlignmentValues.Center, TablePositionYAlignment = VerticalAlignmentValues. };
            //TableOverlap tableOverlap1 = new TableOverlap() { Val = TableOverlapValues.Never };
            // TableWidth tableWidth1 = new TableWidth() { Width = "0", Type = TableWidthUnitValues.Auto };
            TableWidth tableWidth1 = new TableWidth() { Width = "10800", Type = TableWidthUnitValues.Dxa };
            TableCellMarginDefault tableCellMarginDefault1 = new TableCellMarginDefault();
            TableCellLeftMargin tableCellLeftMargin1 = new TableCellLeftMargin() { Width = 115, Type = TableWidthValues.Dxa };
            TableCellRightMargin tableCellRightMargin1 = new TableCellRightMargin() { Width = 100, Type = TableWidthValues.Dxa };

            TableIndentation tableIndentation1 = new TableIndentation() { Width = 90, Type = TableWidthUnitValues.Dxa };

            tableCellMarginDefault1.Append(tableCellLeftMargin1);
            tableCellMarginDefault1.Append(tableCellRightMargin1);
            TableLook tableLook1 = new TableLook() { Val = "04A0", FirstRow = true, LastRow = false, FirstColumn = true, LastColumn = false, NoHorizontalBand = false, NoVerticalBand = true };

            tableProperties1.Append(tableStyle1);
            //  tableProperties1.Append(tablePositionProperties1);
            // tableProperties1.Append(tableOverlap1);
            tableProperties1.Append(tableWidth1);
            tableProperties1.Append(tableCellMarginDefault1);
            tableProperties1.Append(tableLook1);
            tableProperties1.Append(tableIndentation1);

            TableGrid tableGrid1 = new TableGrid();
            GridColumn gridColumn1 = new GridColumn() { Width = "1350" };
            GridColumn gridColumn2 = new GridColumn() { Width = "1900" };
            GridColumn gridColumn3 = new GridColumn() { Width = "1900" };
            GridColumn gridColumn4 = new GridColumn() { Width = "1900" };
            GridColumn gridColumn5 = new GridColumn() { Width = "1900" };
            GridColumn gridColumn6 = new GridColumn() { Width = "1850" };

            tableGrid1.Append(gridColumn1);
            tableGrid1.Append(gridColumn2);
            tableGrid1.Append(gridColumn3);
            tableGrid1.Append(gridColumn4);
            tableGrid1.Append(gridColumn5);
            tableGrid1.Append(gridColumn6);

            TableRow tableRow1 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "006F50BA", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties1 = new TableRowProperties();
            TableRowHeight tableRowHeight1 = new TableRowHeight() { Val = (UInt32Value)800U };

            tableRowProperties1.Append(tableRowHeight1);

            TableCell tableCell1 = new TableCell();

            TableCellProperties tableCellProperties1 = new TableCellProperties();
            TableCellWidth tableCellWidth1 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment1 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties1.Append(tableCellWidth1);
            tableCellProperties1.Append(tableCellVerticalAlignment1);

            Paragraph paragraph1 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            Justification justification1 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties1 = new ParagraphMarkRunProperties();
            RunFonts runFonts1 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize1 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript1 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties1.Append(runFonts1);
            paragraphMarkRunProperties1.Append(fontSize1);
            paragraphMarkRunProperties1.Append(fontSizeComplexScript1);

            paragraphProperties1.Append(justification1);
            paragraphProperties1.Append(paragraphMarkRunProperties1);

            Run run1 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties1 = new RunProperties();
            RunFonts runFonts2 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize2 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript2 = new FontSizeComplexScript() { Val = "28" };

            runProperties1.Append(runFonts2);
            runProperties1.Append(fontSize2);
            runProperties1.Append(fontSizeComplexScript2);
            Text text1 = new Text();
            text1.Text = "FY";

            run1.Append(runProperties1);
            run1.Append(text1);

            paragraph1.Append(paragraphProperties1);
            paragraph1.Append(run1);

            tableCell1.Append(tableCellProperties1);
            tableCell1.Append(paragraph1);

            TableCell tableCell2 = new TableCell();

            TableCellProperties tableCellProperties2 = new TableCellProperties();
            TableCellWidth tableCellWidth2 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment2 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties2.Append(tableCellWidth2);
            tableCellProperties2.Append(tableCellVerticalAlignment2);

            Paragraph paragraph2 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties2 = new ParagraphProperties();
            Justification justification2 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties2 = new ParagraphMarkRunProperties();
            RunFonts runFonts3 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize3 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript3 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties2.Append(runFonts3);
            paragraphMarkRunProperties2.Append(fontSize3);
            paragraphMarkRunProperties2.Append(fontSizeComplexScript3);

            paragraphProperties2.Append(justification2);
            paragraphProperties2.Append(paragraphMarkRunProperties2);

            Run run2 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties2 = new RunProperties();
            RunFonts runFonts4 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize4 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript4 = new FontSizeComplexScript() { Val = "28" };

            runProperties2.Append(runFonts4);
            runProperties2.Append(fontSize4);
            runProperties2.Append(fontSizeComplexScript4);
            Text text2 = new Text();
            text2.Text = "FY Budgeted";

            run2.Append(runProperties2);
            run2.Append(text2);

            paragraph2.Append(paragraphProperties2);
            paragraph2.Append(run2);

            tableCell2.Append(tableCellProperties2);
            tableCell2.Append(paragraph2);

            TableCell tableCell3 = new TableCell();

            TableCellProperties tableCellProperties3 = new TableCellProperties();
            TableCellWidth tableCellWidth3 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment3 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties3.Append(tableCellWidth3);
            tableCellProperties3.Append(tableCellVerticalAlignment3);

            Paragraph paragraph3 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties3 = new ParagraphProperties();
            Justification justification3 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties3 = new ParagraphMarkRunProperties();
            RunFonts runFonts5 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize5 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript5 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties3.Append(runFonts5);
            paragraphMarkRunProperties3.Append(fontSize5);
            paragraphMarkRunProperties3.Append(fontSizeComplexScript5);

            paragraphProperties3.Append(justification3);
            paragraphProperties3.Append(paragraphMarkRunProperties3);

            Run run3 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties3 = new RunProperties();
            RunFonts runFonts6 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize6 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript6 = new FontSizeComplexScript() { Val = "28" };

            runProperties3.Append(runFonts6);
            runProperties3.Append(fontSize6);
            runProperties3.Append(fontSizeComplexScript6);
            Text text3 = new Text();
            text3.Text = "FY Spent";

            run3.Append(runProperties3);
            run3.Append(text3);

            paragraph3.Append(paragraphProperties3);
            paragraph3.Append(run3);

            tableCell3.Append(tableCellProperties3);
            tableCell3.Append(paragraph3);

            TableCell tableCell4 = new TableCell();

            TableCellProperties tableCellProperties4 = new TableCellProperties();
            TableCellWidth tableCellWidth4 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment4 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties4.Append(tableCellWidth4);
            tableCellProperties4.Append(tableCellVerticalAlignment4);

            Paragraph paragraph4 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties4 = new ParagraphProperties();
            Justification justification4 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties4 = new ParagraphMarkRunProperties();
            RunFonts runFonts7 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize7 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript7 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties4.Append(runFonts7);
            paragraphMarkRunProperties4.Append(fontSize7);
            paragraphMarkRunProperties4.Append(fontSizeComplexScript7);

            paragraphProperties4.Append(justification4);
            paragraphProperties4.Append(paragraphMarkRunProperties4);

            Run run4 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties4 = new RunProperties();
            RunFonts runFonts8 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize8 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript8 = new FontSizeComplexScript() { Val = "28" };

            runProperties4.Append(runFonts8);
            runProperties4.Append(fontSize8);
            runProperties4.Append(fontSizeComplexScript8);
            Text text4 = new Text();
            text4.Text = "Cumulative Budgeted";

            run4.Append(runProperties4);
            run4.Append(text4);

            paragraph4.Append(paragraphProperties4);
            paragraph4.Append(run4);

            tableCell4.Append(tableCellProperties4);
            tableCell4.Append(paragraph4);

            TableCell tableCell5 = new TableCell();

            TableCellProperties tableCellProperties5 = new TableCellProperties();
            TableCellWidth tableCellWidth5 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment5 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties5.Append(tableCellWidth5);
            tableCellProperties5.Append(tableCellVerticalAlignment5);

            Paragraph paragraph5 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties5 = new ParagraphProperties();
            Justification justification5 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties5 = new ParagraphMarkRunProperties();
            RunFonts runFonts9 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize9 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript9 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties5.Append(runFonts9);
            paragraphMarkRunProperties5.Append(fontSize9);
            paragraphMarkRunProperties5.Append(fontSizeComplexScript9);

            paragraphProperties5.Append(justification5);
            paragraphProperties5.Append(paragraphMarkRunProperties5);

            Run run5 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties5 = new RunProperties();
            RunFonts runFonts10 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize10 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript10 = new FontSizeComplexScript() { Val = "28" };

            runProperties5.Append(runFonts10);
            runProperties5.Append(fontSize10);
            runProperties5.Append(fontSizeComplexScript10);
            Text text5 = new Text();
            text5.Text = "Cumulative Spent";

            run5.Append(runProperties5);
            run5.Append(text5);

            paragraph5.Append(paragraphProperties5);
            paragraph5.Append(run5);

            tableCell5.Append(tableCellProperties5);
            tableCell5.Append(paragraph5);

            TableCell tableCell6 = new TableCell();

            TableCellProperties tableCellProperties6 = new TableCellProperties();
            TableCellWidth tableCellWidth6 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            TableCellVerticalAlignment tableCellVerticalAlignment6 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties6.Append(tableCellWidth6);
            tableCellProperties6.Append(tableCellVerticalAlignment6);

            Paragraph paragraph6 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "006F50BA" };

            ParagraphProperties paragraphProperties6 = new ParagraphProperties();
            Justification justification6 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties6 = new ParagraphMarkRunProperties();
            RunFonts runFonts11 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize11 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript11 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties6.Append(runFonts11);
            paragraphMarkRunProperties6.Append(fontSize11);
            paragraphMarkRunProperties6.Append(fontSizeComplexScript11);

            paragraphProperties6.Append(justification6);
            paragraphProperties6.Append(paragraphMarkRunProperties6);

            Run run6 = new Run() { RsidRunProperties = "006F50BA" };

            RunProperties runProperties6 = new RunProperties();
            RunFonts runFonts12 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize12 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript12 = new FontSizeComplexScript() { Val = "28" };

            runProperties6.Append(runFonts12);
            runProperties6.Append(fontSize12);
            runProperties6.Append(fontSizeComplexScript12);
            Text text6 = new Text();
            text6.Text = "Cumulative Balance";

            run6.Append(runProperties6);
            run6.Append(text6);

            paragraph6.Append(paragraphProperties6);
            paragraph6.Append(run6);

            tableCell6.Append(tableCellProperties6);
            tableCell6.Append(paragraph6);

            tableRow1.Append(tableRowProperties1);
            tableRow1.Append(tableCell1);
            tableRow1.Append(tableCell2);
            tableRow1.Append(tableCell3);
            tableRow1.Append(tableCell4);
            tableRow1.Append(tableCell5);
            tableRow1.Append(tableCell6);

            TableRow tableRow2 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties2 = new TableRowProperties();
            TableRowHeight tableRowHeight2 = new TableRowHeight() { Val = (UInt32Value)432U };

            tableRowProperties2.Append(tableRowHeight2);

            TableCell tableCell7 = new TableCell();

            TableCellProperties tableCellProperties7 = new TableCellProperties();
            TableCellWidth tableCellWidth7 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading1 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment7 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties7.Append(tableCellWidth7);
            if (Shading1) { tableCellProperties7.Append(shading1); }

            tableCellProperties7.Append(tableCellVerticalAlignment7);

            Paragraph paragraph7 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties7 = new ParagraphProperties();
            Justification justification7 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties7 = new ParagraphMarkRunProperties();
            RunFonts runFonts13 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize13 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript13 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties7.Append(runFonts13);
            paragraphMarkRunProperties7.Append(fontSize13);
            paragraphMarkRunProperties7.Append(fontSizeComplexScript13);

            paragraphProperties7.Append(justification7);
            paragraphProperties7.Append(paragraphMarkRunProperties7);

            Run run7 = new Run();

            RunProperties runProperties7 = new RunProperties();
            RunFonts runFonts14 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize14 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript14 = new FontSizeComplexScript() { Val = "28" };

            runProperties7.Append(runFonts14);
            runProperties7.Append(fontSize14);
            runProperties7.Append(fontSizeComplexScript14);
            Text text7 = new Text();
            //text7.Text = "Fy1";
            text7.Text = Fy1;

            run7.Append(runProperties7);
            run7.Append(text7);

            paragraph7.Append(paragraphProperties7);
            paragraph7.Append(run7);

            tableCell7.Append(tableCellProperties7);
            tableCell7.Append(paragraph7);

            TableCell tableCell8 = new TableCell();

            TableCellProperties tableCellProperties8 = new TableCellProperties();
            TableCellWidth tableCellWidth8 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading2 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment8 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties8.Append(tableCellWidth8);
            if (Shading1) { tableCellProperties8.Append(shading2); }
            tableCellProperties8.Append(tableCellVerticalAlignment8);

            Paragraph paragraph8 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties8 = new ParagraphProperties();
            Justification justification8 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties8 = new ParagraphMarkRunProperties();
            RunFonts runFonts15 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize15 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript15 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties8.Append(runFonts15);
            paragraphMarkRunProperties8.Append(fontSize15);
            paragraphMarkRunProperties8.Append(fontSizeComplexScript15);

            paragraphProperties8.Append(justification8);
            paragraphProperties8.Append(paragraphMarkRunProperties8);

            Run run8 = new Run();

            RunProperties runProperties8 = new RunProperties();
            RunFonts runFonts16 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize16 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript16 = new FontSizeComplexScript() { Val = "28" };

            runProperties8.Append(runFonts16);
            runProperties8.Append(fontSize16);
            runProperties8.Append(fontSizeComplexScript16);
            Text text8 = new Text();
            text8.Text = Bybud1;

            run8.Append(runProperties8);
            run8.Append(text8);

            paragraph8.Append(paragraphProperties8);
            paragraph8.Append(run8);

            tableCell8.Append(tableCellProperties8);
            tableCell8.Append(paragraph8);

            TableCell tableCell9 = new TableCell();

            TableCellProperties tableCellProperties9 = new TableCellProperties();
            TableCellWidth tableCellWidth9 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading3 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment9 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties9.Append(tableCellWidth9);
            if (Shading1) { tableCellProperties9.Append(shading3); }
            tableCellProperties9.Append(tableCellVerticalAlignment9);

            Paragraph paragraph9 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties9 = new ParagraphProperties();
            Justification justification9 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties9 = new ParagraphMarkRunProperties();
            RunFonts runFonts17 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize17 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript17 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties9.Append(runFonts17);
            paragraphMarkRunProperties9.Append(fontSize17);
            paragraphMarkRunProperties9.Append(fontSizeComplexScript17);

            paragraphProperties9.Append(justification9);
            paragraphProperties9.Append(paragraphMarkRunProperties9);

            Run run9 = new Run();

            RunProperties runProperties9 = new RunProperties();
            RunFonts runFonts18 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize18 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript18 = new FontSizeComplexScript() { Val = "28" };

            runProperties9.Append(runFonts18);
            runProperties9.Append(fontSize18);
            runProperties9.Append(fontSizeComplexScript18);
            Text text9 = new Text();
            text9.Text = Fyspent1;

            run9.Append(runProperties9);
            run9.Append(text9);

            paragraph9.Append(paragraphProperties9);
            paragraph9.Append(run9);

            tableCell9.Append(tableCellProperties9);
            tableCell9.Append(paragraph9);

            TableCell tableCell10 = new TableCell();

            TableCellProperties tableCellProperties10 = new TableCellProperties();
            TableCellWidth tableCellWidth10 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading4 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment10 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties10.Append(tableCellWidth10);
            if (Shading1)
            {
                tableCellProperties10.Append(shading4);
            }
            tableCellProperties10.Append(tableCellVerticalAlignment10);

            Paragraph paragraph10 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties10 = new ParagraphProperties();
            Justification justification10 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties10 = new ParagraphMarkRunProperties();
            RunFonts runFonts19 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize19 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript19 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties10.Append(runFonts19);
            paragraphMarkRunProperties10.Append(fontSize19);
            paragraphMarkRunProperties10.Append(fontSizeComplexScript19);

            paragraphProperties10.Append(justification10);
            paragraphProperties10.Append(paragraphMarkRunProperties10);

            Run run10 = new Run();

            RunProperties runProperties10 = new RunProperties();
            RunFonts runFonts20 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize20 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript20 = new FontSizeComplexScript() { Val = "28" };

            runProperties10.Append(runFonts20);
            runProperties10.Append(fontSize20);
            runProperties10.Append(fontSizeComplexScript20);
            Text text10 = new Text();
            text10.Text = Cumbud1;

            run10.Append(runProperties10);
            run10.Append(text10);

            paragraph10.Append(paragraphProperties10);
            paragraph10.Append(run10);

            tableCell10.Append(tableCellProperties10);
            tableCell10.Append(paragraph10);

            TableCell tableCell11 = new TableCell();

            TableCellProperties tableCellProperties11 = new TableCellProperties();
            TableCellWidth tableCellWidth11 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading5 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment11 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties11.Append(tableCellWidth11);
            if (Shading1)
            {
                tableCellProperties11.Append(shading5);
            }
            tableCellProperties11.Append(tableCellVerticalAlignment11);

            Paragraph paragraph11 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties11 = new ParagraphProperties();
            Justification justification11 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties11 = new ParagraphMarkRunProperties();
            RunFonts runFonts21 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize21 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript21 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties11.Append(runFonts21);
            paragraphMarkRunProperties11.Append(fontSize21);
            paragraphMarkRunProperties11.Append(fontSizeComplexScript21);

            paragraphProperties11.Append(justification11);
            paragraphProperties11.Append(paragraphMarkRunProperties11);

            Run run11 = new Run();

            RunProperties runProperties11 = new RunProperties();
            RunFonts runFonts22 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize22 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript22 = new FontSizeComplexScript() { Val = "28" };

            runProperties11.Append(runFonts22);
            runProperties11.Append(fontSize22);
            runProperties11.Append(fontSizeComplexScript22);
            Text text11 = new Text();
            text11.Text = Cumspent1;

            run11.Append(runProperties11);
            run11.Append(text11);

            paragraph11.Append(paragraphProperties11);
            paragraph11.Append(run11);

            tableCell11.Append(tableCellProperties11);
            tableCell11.Append(paragraph11);

            TableCell tableCell12 = new TableCell();

            TableCellProperties tableCellProperties12 = new TableCellProperties();
            TableCellWidth tableCellWidth12 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading6 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment12 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties12.Append(tableCellWidth12);
            if (Shading1)
            {
                tableCellProperties12.Append(shading6);
            }
            tableCellProperties12.Append(tableCellVerticalAlignment12);

            Paragraph paragraph12 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "006F50BA", RsidParagraphProperties = "006F50BA", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties12 = new ParagraphProperties();
            Justification justification12 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties12 = new ParagraphMarkRunProperties();
            RunFonts runFonts23 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize23 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript23 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties12.Append(runFonts23);
            paragraphMarkRunProperties12.Append(fontSize23);
            paragraphMarkRunProperties12.Append(fontSizeComplexScript23);

            paragraphProperties12.Append(justification12);
            paragraphProperties12.Append(paragraphMarkRunProperties12);

            Run run12 = new Run();

            RunProperties runProperties12 = new RunProperties();
            RunFonts runFonts24 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize24 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript24 = new FontSizeComplexScript() { Val = "28" };

            runProperties12.Append(runFonts24);
            runProperties12.Append(fontSize24);
            runProperties12.Append(fontSizeComplexScript24);
            Text text12 = new Text();
            text12.Text = Cumbal1;

            run12.Append(runProperties12);
            run12.Append(text12);

            paragraph12.Append(paragraphProperties12);
            paragraph12.Append(run12);

            tableCell12.Append(tableCellProperties12);
            tableCell12.Append(paragraph12);

            tableRow2.Append(tableRowProperties2);
            tableRow2.Append(tableCell7);
            tableRow2.Append(tableCell8);
            tableRow2.Append(tableCell9);
            tableRow2.Append(tableCell10);
            tableRow2.Append(tableCell11);
            tableRow2.Append(tableCell12);

            TableRow tableRow3 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties3 = new TableRowProperties();
            TableRowHeight tableRowHeight3 = new TableRowHeight() { Val = (UInt32Value)408U };

            tableRowProperties3.Append(tableRowHeight3);

            TableCell tableCell13 = new TableCell();

            TableCellProperties tableCellProperties13 = new TableCellProperties();
            TableCellWidth tableCellWidth13 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading7 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment13 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties13.Append(tableCellWidth13);
            if (Shading2)
            {
                tableCellProperties13.Append(shading7);
            }
            tableCellProperties13.Append(tableCellVerticalAlignment13);

            Paragraph paragraph13 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties13 = new ParagraphProperties();
            Justification justification13 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties13 = new ParagraphMarkRunProperties();
            RunFonts runFonts25 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize25 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript25 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties13.Append(runFonts25);
            paragraphMarkRunProperties13.Append(fontSize25);
            paragraphMarkRunProperties13.Append(fontSizeComplexScript25);

            paragraphProperties13.Append(justification13);
            paragraphProperties13.Append(paragraphMarkRunProperties13);

            Run run13 = new Run();

            RunProperties runProperties13 = new RunProperties();
            RunFonts runFonts26 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize26 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript26 = new FontSizeComplexScript() { Val = "28" };

            runProperties13.Append(runFonts26);
            runProperties13.Append(fontSize26);
            runProperties13.Append(fontSizeComplexScript26);
            Text text13 = new Text();
            text13.Text = Fy2;

            run13.Append(runProperties13);
            run13.Append(text13);

            paragraph13.Append(paragraphProperties13);
            paragraph13.Append(run13);

            tableCell13.Append(tableCellProperties13);
            tableCell13.Append(paragraph13);

            TableCell tableCell14 = new TableCell();

            TableCellProperties tableCellProperties14 = new TableCellProperties();
            TableCellWidth tableCellWidth14 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading8 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment14 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties14.Append(tableCellWidth14);
            if (Shading2)
            {
                tableCellProperties14.Append(shading8);
            }
            tableCellProperties14.Append(tableCellVerticalAlignment14);

            Paragraph paragraph14 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties14 = new ParagraphProperties();
            Justification justification14 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties14 = new ParagraphMarkRunProperties();
            RunFonts runFonts27 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize27 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript27 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties14.Append(runFonts27);
            paragraphMarkRunProperties14.Append(fontSize27);
            paragraphMarkRunProperties14.Append(fontSizeComplexScript27);

            paragraphProperties14.Append(justification14);
            paragraphProperties14.Append(paragraphMarkRunProperties14);

            Run run14 = new Run();

            RunProperties runProperties14 = new RunProperties();
            RunFonts runFonts28 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize28 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript28 = new FontSizeComplexScript() { Val = "28" };

            runProperties14.Append(runFonts28);
            runProperties14.Append(fontSize28);
            runProperties14.Append(fontSizeComplexScript28);
            Text text14 = new Text();
            text14.Text = Bybud2;

            run14.Append(runProperties14);
            run14.Append(text14);

            paragraph14.Append(paragraphProperties14);
            paragraph14.Append(run14);

            tableCell14.Append(tableCellProperties14);
            tableCell14.Append(paragraph14);

            TableCell tableCell15 = new TableCell();

            TableCellProperties tableCellProperties15 = new TableCellProperties();
            TableCellWidth tableCellWidth15 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading9 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment15 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties15.Append(tableCellWidth15);
            if (Shading2)
            {
                tableCellProperties15.Append(shading9);
            }
            tableCellProperties15.Append(tableCellVerticalAlignment15);

            Paragraph paragraph15 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties15 = new ParagraphProperties();
            Justification justification15 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties15 = new ParagraphMarkRunProperties();
            RunFonts runFonts29 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize29 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript29 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties15.Append(runFonts29);
            paragraphMarkRunProperties15.Append(fontSize29);
            paragraphMarkRunProperties15.Append(fontSizeComplexScript29);

            paragraphProperties15.Append(justification15);
            paragraphProperties15.Append(paragraphMarkRunProperties15);

            Run run15 = new Run();

            RunProperties runProperties15 = new RunProperties();
            RunFonts runFonts30 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize30 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript30 = new FontSizeComplexScript() { Val = "28" };

            runProperties15.Append(runFonts30);
            runProperties15.Append(fontSize30);
            runProperties15.Append(fontSizeComplexScript30);
            Text text15 = new Text();
            text15.Text = Fyspent2;

            run15.Append(runProperties15);
            run15.Append(text15);

            paragraph15.Append(paragraphProperties15);
            paragraph15.Append(run15);

            tableCell15.Append(tableCellProperties15);
            tableCell15.Append(paragraph15);

            TableCell tableCell16 = new TableCell();

            TableCellProperties tableCellProperties16 = new TableCellProperties();
            TableCellWidth tableCellWidth16 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading10 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment16 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties16.Append(tableCellWidth16);
            if (Shading2)
            {
                tableCellProperties16.Append(shading10);
            }
            tableCellProperties16.Append(tableCellVerticalAlignment16);

            Paragraph paragraph16 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties16 = new ParagraphProperties();
            Justification justification16 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties16 = new ParagraphMarkRunProperties();
            RunFonts runFonts31 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize31 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript31 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties16.Append(runFonts31);
            paragraphMarkRunProperties16.Append(fontSize31);
            paragraphMarkRunProperties16.Append(fontSizeComplexScript31);

            paragraphProperties16.Append(justification16);
            paragraphProperties16.Append(paragraphMarkRunProperties16);

            Run run16 = new Run();

            RunProperties runProperties16 = new RunProperties();
            RunFonts runFonts32 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize32 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript32 = new FontSizeComplexScript() { Val = "28" };

            runProperties16.Append(runFonts32);
            runProperties16.Append(fontSize32);
            runProperties16.Append(fontSizeComplexScript32);
            Text text16 = new Text();
            text16.Text = Cumbud2;

            run16.Append(runProperties16);
            run16.Append(text16);

            paragraph16.Append(paragraphProperties16);
            paragraph16.Append(run16);

            tableCell16.Append(tableCellProperties16);
            tableCell16.Append(paragraph16);

            TableCell tableCell17 = new TableCell();

            TableCellProperties tableCellProperties17 = new TableCellProperties();
            TableCellWidth tableCellWidth17 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading11 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment17 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties17.Append(tableCellWidth17);
            if (Shading2)
            {
                tableCellProperties17.Append(shading11);
            }
            tableCellProperties17.Append(tableCellVerticalAlignment17);

            Paragraph paragraph17 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties17 = new ParagraphProperties();
            Justification justification17 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties17 = new ParagraphMarkRunProperties();
            RunFonts runFonts33 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize33 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript33 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties17.Append(runFonts33);
            paragraphMarkRunProperties17.Append(fontSize33);
            paragraphMarkRunProperties17.Append(fontSizeComplexScript33);

            paragraphProperties17.Append(justification17);
            paragraphProperties17.Append(paragraphMarkRunProperties17);

            Run run17 = new Run();

            RunProperties runProperties17 = new RunProperties();
            RunFonts runFonts34 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize34 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript34 = new FontSizeComplexScript() { Val = "28" };

            runProperties17.Append(runFonts34);
            runProperties17.Append(fontSize34);
            runProperties17.Append(fontSizeComplexScript34);
            Text text17 = new Text();
            text17.Text = Cumspent2;

            run17.Append(runProperties17);
            run17.Append(text17);

            paragraph17.Append(paragraphProperties17);
            paragraph17.Append(run17);

            tableCell17.Append(tableCellProperties17);
            tableCell17.Append(paragraph17);

            TableCell tableCell18 = new TableCell();

            TableCellProperties tableCellProperties18 = new TableCellProperties();
            TableCellWidth tableCellWidth18 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading12 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment18 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties18.Append(tableCellWidth18);
            if (Shading2)
            {
                tableCellProperties18.Append(shading12);
            }
            tableCellProperties18.Append(tableCellVerticalAlignment18);

            Paragraph paragraph18 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties18 = new ParagraphProperties();
            Justification justification18 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties18 = new ParagraphMarkRunProperties();
            RunFonts runFonts35 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize35 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript35 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties18.Append(runFonts35);
            paragraphMarkRunProperties18.Append(fontSize35);
            paragraphMarkRunProperties18.Append(fontSizeComplexScript35);

            paragraphProperties18.Append(justification18);
            paragraphProperties18.Append(paragraphMarkRunProperties18);

            Run run18 = new Run();

            RunProperties runProperties18 = new RunProperties();
            RunFonts runFonts36 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize36 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript36 = new FontSizeComplexScript() { Val = "28" };

            runProperties18.Append(runFonts36);
            runProperties18.Append(fontSize36);
            runProperties18.Append(fontSizeComplexScript36);
            Text text18 = new Text();
            text18.Text = Cumbal2;

            run18.Append(runProperties18);
            run18.Append(text18);

            paragraph18.Append(paragraphProperties18);
            paragraph18.Append(run18);

            tableCell18.Append(tableCellProperties18);
            tableCell18.Append(paragraph18);

            tableRow3.Append(tableRowProperties3);
            tableRow3.Append(tableCell13);
            tableRow3.Append(tableCell14);
            tableRow3.Append(tableCell15);
            tableRow3.Append(tableCell16);
            tableRow3.Append(tableCell17);
            tableRow3.Append(tableCell18);

            TableRow tableRow4 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties4 = new TableRowProperties();
            TableRowHeight tableRowHeight4 = new TableRowHeight() { Val = (UInt32Value)432U };

            tableRowProperties4.Append(tableRowHeight4);

            TableCell tableCell19 = new TableCell();

            TableCellProperties tableCellProperties19 = new TableCellProperties();
            TableCellWidth tableCellWidth19 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading13 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment19 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties19.Append(tableCellWidth19);
            if (Shading3)
            {
                tableCellProperties19.Append(shading13);
            }
            tableCellProperties19.Append(tableCellVerticalAlignment19);

            Paragraph paragraph19 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties19 = new ParagraphProperties();
            Justification justification19 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties19 = new ParagraphMarkRunProperties();
            RunFonts runFonts37 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize37 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript37 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties19.Append(runFonts37);
            paragraphMarkRunProperties19.Append(fontSize37);
            paragraphMarkRunProperties19.Append(fontSizeComplexScript37);

            paragraphProperties19.Append(justification19);
            paragraphProperties19.Append(paragraphMarkRunProperties19);

            Run run19 = new Run();

            RunProperties runProperties19 = new RunProperties();
            RunFonts runFonts38 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize38 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript38 = new FontSizeComplexScript() { Val = "28" };

            runProperties19.Append(runFonts38);
            runProperties19.Append(fontSize38);
            runProperties19.Append(fontSizeComplexScript38);
            Text text19 = new Text();
            text19.Text = Fy3;

            run19.Append(runProperties19);
            run19.Append(text19);

            paragraph19.Append(paragraphProperties19);
            paragraph19.Append(run19);

            tableCell19.Append(tableCellProperties19);
            tableCell19.Append(paragraph19);

            TableCell tableCell20 = new TableCell();

            TableCellProperties tableCellProperties20 = new TableCellProperties();
            TableCellWidth tableCellWidth20 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading14 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment20 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties20.Append(tableCellWidth20);
            if (Shading3)
            {
                tableCellProperties20.Append(shading14);
            }
            tableCellProperties20.Append(tableCellVerticalAlignment20);

            Paragraph paragraph20 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties20 = new ParagraphProperties();
            Justification justification20 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties20 = new ParagraphMarkRunProperties();
            RunFonts runFonts39 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize39 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript39 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties20.Append(runFonts39);
            paragraphMarkRunProperties20.Append(fontSize39);
            paragraphMarkRunProperties20.Append(fontSizeComplexScript39);

            paragraphProperties20.Append(justification20);
            paragraphProperties20.Append(paragraphMarkRunProperties20);

            Run run20 = new Run();

            RunProperties runProperties20 = new RunProperties();
            RunFonts runFonts40 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize40 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript40 = new FontSizeComplexScript() { Val = "28" };

            runProperties20.Append(runFonts40);
            runProperties20.Append(fontSize40);
            runProperties20.Append(fontSizeComplexScript40);
            Text text20 = new Text();
            text20.Text = Bybud3;

            run20.Append(runProperties20);
            run20.Append(text20);

            paragraph20.Append(paragraphProperties20);
            paragraph20.Append(run20);

            tableCell20.Append(tableCellProperties20);
            tableCell20.Append(paragraph20);

            TableCell tableCell21 = new TableCell();

            TableCellProperties tableCellProperties21 = new TableCellProperties();
            TableCellWidth tableCellWidth21 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading15 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment21 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties21.Append(tableCellWidth21);
            if (Shading3)
            {
                tableCellProperties21.Append(shading15);
            }
            tableCellProperties21.Append(tableCellVerticalAlignment21);

            Paragraph paragraph21 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties21 = new ParagraphProperties();
            Justification justification21 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties21 = new ParagraphMarkRunProperties();
            RunFonts runFonts41 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize41 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript41 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties21.Append(runFonts41);
            paragraphMarkRunProperties21.Append(fontSize41);
            paragraphMarkRunProperties21.Append(fontSizeComplexScript41);

            paragraphProperties21.Append(justification21);
            paragraphProperties21.Append(paragraphMarkRunProperties21);

            Run run21 = new Run();

            RunProperties runProperties21 = new RunProperties();
            RunFonts runFonts42 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize42 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript42 = new FontSizeComplexScript() { Val = "28" };

            runProperties21.Append(runFonts42);
            runProperties21.Append(fontSize42);
            runProperties21.Append(fontSizeComplexScript42);
            Text text21 = new Text();
            text21.Text = Fyspent3;

            run21.Append(runProperties21);
            run21.Append(text21);

            paragraph21.Append(paragraphProperties21);
            paragraph21.Append(run21);

            tableCell21.Append(tableCellProperties21);
            tableCell21.Append(paragraph21);

            TableCell tableCell22 = new TableCell();

            TableCellProperties tableCellProperties22 = new TableCellProperties();
            TableCellWidth tableCellWidth22 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading16 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment22 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties22.Append(tableCellWidth22);
            if (Shading3)
            {
                tableCellProperties22.Append(shading16);
            }
            tableCellProperties22.Append(tableCellVerticalAlignment22);

            Paragraph paragraph22 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties22 = new ParagraphProperties();
            Justification justification22 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties22 = new ParagraphMarkRunProperties();
            RunFonts runFonts43 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize43 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript43 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties22.Append(runFonts43);
            paragraphMarkRunProperties22.Append(fontSize43);
            paragraphMarkRunProperties22.Append(fontSizeComplexScript43);

            paragraphProperties22.Append(justification22);
            paragraphProperties22.Append(paragraphMarkRunProperties22);

            Run run22 = new Run();

            RunProperties runProperties22 = new RunProperties();
            RunFonts runFonts44 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize44 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript44 = new FontSizeComplexScript() { Val = "28" };

            runProperties22.Append(runFonts44);
            runProperties22.Append(fontSize44);
            runProperties22.Append(fontSizeComplexScript44);
            Text text22 = new Text();
            text22.Text = Cumbud3;

            run22.Append(runProperties22);
            run22.Append(text22);

            paragraph22.Append(paragraphProperties22);
            paragraph22.Append(run22);

            tableCell22.Append(tableCellProperties22);
            tableCell22.Append(paragraph22);

            TableCell tableCell23 = new TableCell();

            TableCellProperties tableCellProperties23 = new TableCellProperties();
            TableCellWidth tableCellWidth23 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading17 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment23 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties23.Append(tableCellWidth23);
            if (Shading3)
            {
                tableCellProperties23.Append(shading17);
            }
            tableCellProperties23.Append(tableCellVerticalAlignment23);

            Paragraph paragraph23 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties23 = new ParagraphProperties();
            Justification justification23 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties23 = new ParagraphMarkRunProperties();
            RunFonts runFonts45 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize45 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript45 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties23.Append(runFonts45);
            paragraphMarkRunProperties23.Append(fontSize45);
            paragraphMarkRunProperties23.Append(fontSizeComplexScript45);

            paragraphProperties23.Append(justification23);
            paragraphProperties23.Append(paragraphMarkRunProperties23);

            Run run23 = new Run();

            RunProperties runProperties23 = new RunProperties();
            RunFonts runFonts46 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize46 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript46 = new FontSizeComplexScript() { Val = "28" };

            runProperties23.Append(runFonts46);
            runProperties23.Append(fontSize46);
            runProperties23.Append(fontSizeComplexScript46);
            Text text23 = new Text();
            text23.Text = Cumspent3;

            run23.Append(runProperties23);
            run23.Append(text23);

            paragraph23.Append(paragraphProperties23);
            paragraph23.Append(run23);

            tableCell23.Append(tableCellProperties23);
            tableCell23.Append(paragraph23);

            TableCell tableCell24 = new TableCell();

            TableCellProperties tableCellProperties24 = new TableCellProperties();
            TableCellWidth tableCellWidth24 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading18 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment24 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties24.Append(tableCellWidth24);
            if (Shading3)
            {
                tableCellProperties24.Append(shading18);
            }
            tableCellProperties24.Append(tableCellVerticalAlignment24);

            Paragraph paragraph24 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties24 = new ParagraphProperties();
            Justification justification24 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties24 = new ParagraphMarkRunProperties();
            RunFonts runFonts47 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize47 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript47 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties24.Append(runFonts47);
            paragraphMarkRunProperties24.Append(fontSize47);
            paragraphMarkRunProperties24.Append(fontSizeComplexScript47);

            paragraphProperties24.Append(justification24);
            paragraphProperties24.Append(paragraphMarkRunProperties24);

            Run run24 = new Run();

            RunProperties runProperties24 = new RunProperties();
            RunFonts runFonts48 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize48 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript48 = new FontSizeComplexScript() { Val = "28" };

            runProperties24.Append(runFonts48);
            runProperties24.Append(fontSize48);
            runProperties24.Append(fontSizeComplexScript48);
            Text text24 = new Text();
            text24.Text = Cumbal3;

            run24.Append(runProperties24);
            run24.Append(text24);

            paragraph24.Append(paragraphProperties24);
            paragraph24.Append(run24);

            tableCell24.Append(tableCellProperties24);
            tableCell24.Append(paragraph24);

            tableRow4.Append(tableRowProperties4);
            tableRow4.Append(tableCell19);
            tableRow4.Append(tableCell20);
            tableRow4.Append(tableCell21);
            tableRow4.Append(tableCell22);
            tableRow4.Append(tableCell23);
            tableRow4.Append(tableCell24);

            TableRow tableRow5 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties5 = new TableRowProperties();
            TableRowHeight tableRowHeight5 = new TableRowHeight() { Val = (UInt32Value)408U };

            tableRowProperties5.Append(tableRowHeight5);

            TableCell tableCell25 = new TableCell();

            TableCellProperties tableCellProperties25 = new TableCellProperties();
            TableCellWidth tableCellWidth25 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading19 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment25 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties25.Append(tableCellWidth25);
            if (Shading4)
            {
                tableCellProperties25.Append(shading19);
            }
            tableCellProperties25.Append(tableCellVerticalAlignment25);

            Paragraph paragraph25 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties25 = new ParagraphProperties();
            Justification justification25 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties25 = new ParagraphMarkRunProperties();
            RunFonts runFonts49 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize49 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript49 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties25.Append(runFonts49);
            paragraphMarkRunProperties25.Append(fontSize49);
            paragraphMarkRunProperties25.Append(fontSizeComplexScript49);

            paragraphProperties25.Append(justification25);
            paragraphProperties25.Append(paragraphMarkRunProperties25);

            Run run25 = new Run();

            RunProperties runProperties25 = new RunProperties();
            RunFonts runFonts50 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize50 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript50 = new FontSizeComplexScript() { Val = "28" };

            runProperties25.Append(runFonts50);
            runProperties25.Append(fontSize50);
            runProperties25.Append(fontSizeComplexScript50);
            Text text25 = new Text();
            text25.Text = Fy4;

            run25.Append(runProperties25);
            run25.Append(text25);

            paragraph25.Append(paragraphProperties25);
            paragraph25.Append(run25);

            tableCell25.Append(tableCellProperties25);
            tableCell25.Append(paragraph25);

            TableCell tableCell26 = new TableCell();

            TableCellProperties tableCellProperties26 = new TableCellProperties();
            TableCellWidth tableCellWidth26 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading20 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment26 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties26.Append(tableCellWidth26);
            if (Shading4)
            {
                tableCellProperties26.Append(shading20);
            }
            tableCellProperties26.Append(tableCellVerticalAlignment26);

            Paragraph paragraph26 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties26 = new ParagraphProperties();
            Justification justification26 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties26 = new ParagraphMarkRunProperties();
            RunFonts runFonts51 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize51 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript51 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties26.Append(runFonts51);
            paragraphMarkRunProperties26.Append(fontSize51);
            paragraphMarkRunProperties26.Append(fontSizeComplexScript51);

            paragraphProperties26.Append(justification26);
            paragraphProperties26.Append(paragraphMarkRunProperties26);

            Run run26 = new Run();

            RunProperties runProperties26 = new RunProperties();
            RunFonts runFonts52 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize52 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript52 = new FontSizeComplexScript() { Val = "28" };

            runProperties26.Append(runFonts52);
            runProperties26.Append(fontSize52);
            runProperties26.Append(fontSizeComplexScript52);
            Text text26 = new Text();
            text26.Text = Bybud4;

            run26.Append(runProperties26);
            run26.Append(text26);

            paragraph26.Append(paragraphProperties26);
            paragraph26.Append(run26);

            tableCell26.Append(tableCellProperties26);
            tableCell26.Append(paragraph26);

            TableCell tableCell27 = new TableCell();

            TableCellProperties tableCellProperties27 = new TableCellProperties();
            TableCellWidth tableCellWidth27 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading21 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment27 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties27.Append(tableCellWidth27);
            if (Shading4)
            {
                tableCellProperties27.Append(shading21);
            }
            tableCellProperties27.Append(tableCellVerticalAlignment27);

            Paragraph paragraph27 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties27 = new ParagraphProperties();
            Justification justification27 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties27 = new ParagraphMarkRunProperties();
            RunFonts runFonts53 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize53 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript53 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties27.Append(runFonts53);
            paragraphMarkRunProperties27.Append(fontSize53);
            paragraphMarkRunProperties27.Append(fontSizeComplexScript53);

            paragraphProperties27.Append(justification27);
            paragraphProperties27.Append(paragraphMarkRunProperties27);

            Run run27 = new Run();

            RunProperties runProperties27 = new RunProperties();
            RunFonts runFonts54 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize54 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript54 = new FontSizeComplexScript() { Val = "28" };

            runProperties27.Append(runFonts54);
            runProperties27.Append(fontSize54);
            runProperties27.Append(fontSizeComplexScript54);
            Text text27 = new Text();
            text27.Text = Fyspent4;

            run27.Append(runProperties27);
            run27.Append(text27);

            paragraph27.Append(paragraphProperties27);
            paragraph27.Append(run27);

            tableCell27.Append(tableCellProperties27);
            tableCell27.Append(paragraph27);

            TableCell tableCell28 = new TableCell();

            TableCellProperties tableCellProperties28 = new TableCellProperties();
            TableCellWidth tableCellWidth28 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading22 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment28 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties28.Append(tableCellWidth28);
            if (Shading4)
            {
                tableCellProperties28.Append(shading22);
            }
            tableCellProperties28.Append(tableCellVerticalAlignment28);

            Paragraph paragraph28 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties28 = new ParagraphProperties();
            Justification justification28 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties28 = new ParagraphMarkRunProperties();
            RunFonts runFonts55 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize55 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript55 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties28.Append(runFonts55);
            paragraphMarkRunProperties28.Append(fontSize55);
            paragraphMarkRunProperties28.Append(fontSizeComplexScript55);

            paragraphProperties28.Append(justification28);
            paragraphProperties28.Append(paragraphMarkRunProperties28);

            Run run28 = new Run();

            RunProperties runProperties28 = new RunProperties();
            RunFonts runFonts56 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize56 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript56 = new FontSizeComplexScript() { Val = "28" };

            runProperties28.Append(runFonts56);
            runProperties28.Append(fontSize56);
            runProperties28.Append(fontSizeComplexScript56);
            Text text28 = new Text();
            text28.Text = Cumbud4;

            run28.Append(runProperties28);
            run28.Append(text28);

            paragraph28.Append(paragraphProperties28);
            paragraph28.Append(run28);

            tableCell28.Append(tableCellProperties28);
            tableCell28.Append(paragraph28);

            TableCell tableCell29 = new TableCell();

            TableCellProperties tableCellProperties29 = new TableCellProperties();
            TableCellWidth tableCellWidth29 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading23 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment29 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties29.Append(tableCellWidth29);
            if (Shading4)
            {
                tableCellProperties29.Append(shading23);
            }
            tableCellProperties29.Append(tableCellVerticalAlignment29);

            Paragraph paragraph29 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties29 = new ParagraphProperties();
            Justification justification29 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties29 = new ParagraphMarkRunProperties();
            RunFonts runFonts57 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize57 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript57 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties29.Append(runFonts57);
            paragraphMarkRunProperties29.Append(fontSize57);
            paragraphMarkRunProperties29.Append(fontSizeComplexScript57);

            paragraphProperties29.Append(justification29);
            paragraphProperties29.Append(paragraphMarkRunProperties29);

            Run run29 = new Run();

            RunProperties runProperties29 = new RunProperties();
            RunFonts runFonts58 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize58 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript58 = new FontSizeComplexScript() { Val = "28" };

            runProperties29.Append(runFonts58);
            runProperties29.Append(fontSize58);
            runProperties29.Append(fontSizeComplexScript58);
            Text text29 = new Text();
            text29.Text = Cumspent4;

            run29.Append(runProperties29);
            run29.Append(text29);

            paragraph29.Append(paragraphProperties29);
            paragraph29.Append(run29);

            tableCell29.Append(tableCellProperties29);
            tableCell29.Append(paragraph29);

            TableCell tableCell30 = new TableCell();

            TableCellProperties tableCellProperties30 = new TableCellProperties();
            TableCellWidth tableCellWidth30 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading24 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment30 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties30.Append(tableCellWidth30);
            if (Shading4)
            {
                tableCellProperties30.Append(shading24);
            }
            tableCellProperties30.Append(tableCellVerticalAlignment30);

            Paragraph paragraph30 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties30 = new ParagraphProperties();
            Justification justification30 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties30 = new ParagraphMarkRunProperties();
            RunFonts runFonts59 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize59 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript59 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties30.Append(runFonts59);
            paragraphMarkRunProperties30.Append(fontSize59);
            paragraphMarkRunProperties30.Append(fontSizeComplexScript59);

            paragraphProperties30.Append(justification30);
            paragraphProperties30.Append(paragraphMarkRunProperties30);

            Run run30 = new Run();

            RunProperties runProperties30 = new RunProperties();
            RunFonts runFonts60 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize60 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript60 = new FontSizeComplexScript() { Val = "28" };

            runProperties30.Append(runFonts60);
            runProperties30.Append(fontSize60);
            runProperties30.Append(fontSizeComplexScript60);
            Text text30 = new Text();
            text30.Text = Cumbal4;

            run30.Append(runProperties30);
            run30.Append(text30);

            paragraph30.Append(paragraphProperties30);
            paragraph30.Append(run30);

            tableCell30.Append(tableCellProperties30);
            tableCell30.Append(paragraph30);

            tableRow5.Append(tableRowProperties5);
            tableRow5.Append(tableCell25);
            tableRow5.Append(tableCell26);
            tableRow5.Append(tableCell27);
            tableRow5.Append(tableCell28);
            tableRow5.Append(tableCell29);
            tableRow5.Append(tableCell30);

            TableRow tableRow6 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties6 = new TableRowProperties();
            TableRowHeight tableRowHeight6 = new TableRowHeight() { Val = (UInt32Value)432U };

            tableRowProperties6.Append(tableRowHeight6);

            TableCell tableCell31 = new TableCell();

            TableCellProperties tableCellProperties31 = new TableCellProperties();
            TableCellWidth tableCellWidth31 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading25 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment31 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties31.Append(tableCellWidth31);
            if (Shading5)
            {
                tableCellProperties31.Append(shading25);
            }
            tableCellProperties31.Append(tableCellVerticalAlignment31);

            Paragraph paragraph31 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties31 = new ParagraphProperties();
            Justification justification31 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties31 = new ParagraphMarkRunProperties();
            RunFonts runFonts61 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize61 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript61 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties31.Append(runFonts61);
            paragraphMarkRunProperties31.Append(fontSize61);
            paragraphMarkRunProperties31.Append(fontSizeComplexScript61);

            paragraphProperties31.Append(justification31);
            paragraphProperties31.Append(paragraphMarkRunProperties31);

            Run run31 = new Run();

            RunProperties runProperties31 = new RunProperties();
            RunFonts runFonts62 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize62 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript62 = new FontSizeComplexScript() { Val = "28" };

            runProperties31.Append(runFonts62);
            runProperties31.Append(fontSize62);
            runProperties31.Append(fontSizeComplexScript62);
            Text text31 = new Text();
            text31.Text = Fy5;

            run31.Append(runProperties31);
            run31.Append(text31);

            paragraph31.Append(paragraphProperties31);
            paragraph31.Append(run31);

            tableCell31.Append(tableCellProperties31);
            tableCell31.Append(paragraph31);

            TableCell tableCell32 = new TableCell();

            TableCellProperties tableCellProperties32 = new TableCellProperties();
            TableCellWidth tableCellWidth32 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading26 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment32 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties32.Append(tableCellWidth32);
            if (Shading5)
            {
                tableCellProperties32.Append(shading26);
            }
            tableCellProperties32.Append(tableCellVerticalAlignment32);

            Paragraph paragraph32 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties32 = new ParagraphProperties();
            Justification justification32 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties32 = new ParagraphMarkRunProperties();
            RunFonts runFonts63 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize63 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript63 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties32.Append(runFonts63);
            paragraphMarkRunProperties32.Append(fontSize63);
            paragraphMarkRunProperties32.Append(fontSizeComplexScript63);

            paragraphProperties32.Append(justification32);
            paragraphProperties32.Append(paragraphMarkRunProperties32);

            Run run32 = new Run();

            RunProperties runProperties32 = new RunProperties();
            RunFonts runFonts64 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize64 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript64 = new FontSizeComplexScript() { Val = "28" };

            runProperties32.Append(runFonts64);
            runProperties32.Append(fontSize64);
            runProperties32.Append(fontSizeComplexScript64);
            Text text32 = new Text();
            text32.Text = Bybud5;

            run32.Append(runProperties32);
            run32.Append(text32);

            paragraph32.Append(paragraphProperties32);
            paragraph32.Append(run32);

            tableCell32.Append(tableCellProperties32);
            tableCell32.Append(paragraph32);

            TableCell tableCell33 = new TableCell();

            TableCellProperties tableCellProperties33 = new TableCellProperties();
            TableCellWidth tableCellWidth33 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading27 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment33 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties33.Append(tableCellWidth33);
            if (Shading5)
            {
                tableCellProperties33.Append(shading27);
            }
            tableCellProperties33.Append(tableCellVerticalAlignment33);

            Paragraph paragraph33 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties33 = new ParagraphProperties();
            Justification justification33 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties33 = new ParagraphMarkRunProperties();
            RunFonts runFonts65 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize65 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript65 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties33.Append(runFonts65);
            paragraphMarkRunProperties33.Append(fontSize65);
            paragraphMarkRunProperties33.Append(fontSizeComplexScript65);

            paragraphProperties33.Append(justification33);
            paragraphProperties33.Append(paragraphMarkRunProperties33);

            Run run33 = new Run();

            RunProperties runProperties33 = new RunProperties();
            RunFonts runFonts66 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize66 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript66 = new FontSizeComplexScript() { Val = "28" };

            runProperties33.Append(runFonts66);
            runProperties33.Append(fontSize66);
            runProperties33.Append(fontSizeComplexScript66);
            Text text33 = new Text();
            text33.Text = Fyspent5;

            run33.Append(runProperties33);
            run33.Append(text33);

            paragraph33.Append(paragraphProperties33);
            paragraph33.Append(run33);

            tableCell33.Append(tableCellProperties33);
            tableCell33.Append(paragraph33);

            TableCell tableCell34 = new TableCell();

            TableCellProperties tableCellProperties34 = new TableCellProperties();
            TableCellWidth tableCellWidth34 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading28 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment34 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties34.Append(tableCellWidth34);
            if (Shading5)
            {
                tableCellProperties34.Append(shading28);
            }
            tableCellProperties34.Append(tableCellVerticalAlignment34);

            Paragraph paragraph34 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties34 = new ParagraphProperties();
            Justification justification34 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties34 = new ParagraphMarkRunProperties();
            RunFonts runFonts67 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize67 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript67 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties34.Append(runFonts67);
            paragraphMarkRunProperties34.Append(fontSize67);
            paragraphMarkRunProperties34.Append(fontSizeComplexScript67);

            paragraphProperties34.Append(justification34);
            paragraphProperties34.Append(paragraphMarkRunProperties34);

            Run run34 = new Run();

            RunProperties runProperties34 = new RunProperties();
            RunFonts runFonts68 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize68 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript68 = new FontSizeComplexScript() { Val = "28" };

            runProperties34.Append(runFonts68);
            runProperties34.Append(fontSize68);
            runProperties34.Append(fontSizeComplexScript68);
            Text text34 = new Text();
            text34.Text = Cumbud5;

            run34.Append(runProperties34);
            run34.Append(text34);

            paragraph34.Append(paragraphProperties34);
            paragraph34.Append(run34);

            tableCell34.Append(tableCellProperties34);
            tableCell34.Append(paragraph34);

            TableCell tableCell35 = new TableCell();

            TableCellProperties tableCellProperties35 = new TableCellProperties();
            TableCellWidth tableCellWidth35 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading29 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment35 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties35.Append(tableCellWidth35);
            if (Shading5)
            {
                tableCellProperties35.Append(shading29);
            }
            tableCellProperties35.Append(tableCellVerticalAlignment35);

            Paragraph paragraph35 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties35 = new ParagraphProperties();
            Justification justification35 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties35 = new ParagraphMarkRunProperties();
            RunFonts runFonts69 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize69 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript69 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties35.Append(runFonts69);
            paragraphMarkRunProperties35.Append(fontSize69);
            paragraphMarkRunProperties35.Append(fontSizeComplexScript69);

            paragraphProperties35.Append(justification35);
            paragraphProperties35.Append(paragraphMarkRunProperties35);

            Run run35 = new Run();

            RunProperties runProperties35 = new RunProperties();
            RunFonts runFonts70 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize70 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript70 = new FontSizeComplexScript() { Val = "28" };

            runProperties35.Append(runFonts70);
            runProperties35.Append(fontSize70);
            runProperties35.Append(fontSizeComplexScript70);
            Text text35 = new Text();
            text35.Text = Cumspent5;

            run35.Append(runProperties35);
            run35.Append(text35);

            paragraph35.Append(paragraphProperties35);
            paragraph35.Append(run35);

            tableCell35.Append(tableCellProperties35);
            tableCell35.Append(paragraph35);

            TableCell tableCell36 = new TableCell();

            TableCellProperties tableCellProperties36 = new TableCellProperties();
            TableCellWidth tableCellWidth36 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading30 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment36 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties36.Append(tableCellWidth36);
            if (Shading5)
            {
                tableCellProperties36.Append(shading30);
            }
            tableCellProperties36.Append(tableCellVerticalAlignment36);

            Paragraph paragraph36 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties36 = new ParagraphProperties();
            Justification justification36 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties36 = new ParagraphMarkRunProperties();
            RunFonts runFonts71 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize71 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript71 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties36.Append(runFonts71);
            paragraphMarkRunProperties36.Append(fontSize71);
            paragraphMarkRunProperties36.Append(fontSizeComplexScript71);

            paragraphProperties36.Append(justification36);
            paragraphProperties36.Append(paragraphMarkRunProperties36);

            Run run36 = new Run();

            RunProperties runProperties36 = new RunProperties();
            RunFonts runFonts72 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize72 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript72 = new FontSizeComplexScript() { Val = "28" };

            runProperties36.Append(runFonts72);
            runProperties36.Append(fontSize72);
            runProperties36.Append(fontSizeComplexScript72);
            Text text36 = new Text();
            text36.Text = Cumbal5;

            run36.Append(runProperties36);
            run36.Append(text36);

            paragraph36.Append(paragraphProperties36);
            paragraph36.Append(run36);

            tableCell36.Append(tableCellProperties36);
            tableCell36.Append(paragraph36);

            tableRow6.Append(tableRowProperties6);
            tableRow6.Append(tableCell31);
            tableRow6.Append(tableCell32);
            tableRow6.Append(tableCell33);
            tableRow6.Append(tableCell34);
            tableRow6.Append(tableCell35);
            tableRow6.Append(tableCell36);

            TableRow tableRow7 = new TableRow() { RsidTableRowMarkRevision = "006F50BA", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties7 = new TableRowProperties();
            TableRowHeight tableRowHeight7 = new TableRowHeight() { Val = (UInt32Value)408U };

            tableRowProperties7.Append(tableRowHeight7);

            TableCell tableCell37 = new TableCell();

            TableCellProperties tableCellProperties37 = new TableCellProperties();
            TableCellWidth tableCellWidth37 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading31 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment37 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties37.Append(tableCellWidth37);
            if (Shading6)
            {
                tableCellProperties37.Append(shading31);
            }
            tableCellProperties37.Append(tableCellVerticalAlignment37);

            Paragraph paragraph37 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties37 = new ParagraphProperties();
            Justification justification37 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties37 = new ParagraphMarkRunProperties();
            RunFonts runFonts73 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize73 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript73 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties37.Append(runFonts73);
            paragraphMarkRunProperties37.Append(fontSize73);
            paragraphMarkRunProperties37.Append(fontSizeComplexScript73);

            paragraphProperties37.Append(justification37);
            paragraphProperties37.Append(paragraphMarkRunProperties37);

            Run run37 = new Run();

            RunProperties runProperties37 = new RunProperties();
            RunFonts runFonts74 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize74 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript74 = new FontSizeComplexScript() { Val = "28" };

            runProperties37.Append(runFonts74);
            runProperties37.Append(fontSize74);
            runProperties37.Append(fontSizeComplexScript74);
            Text text37 = new Text();
            text37.Text = Fy6;

            run37.Append(runProperties37);
            run37.Append(text37);

            paragraph37.Append(paragraphProperties37);
            paragraph37.Append(run37);

            tableCell37.Append(tableCellProperties37);
            tableCell37.Append(paragraph37);

            TableCell tableCell38 = new TableCell();

            TableCellProperties tableCellProperties38 = new TableCellProperties();
            TableCellWidth tableCellWidth38 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading32 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment38 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties38.Append(tableCellWidth38);
            if (Shading6)
            {
                tableCellProperties38.Append(shading32);
            }
            tableCellProperties38.Append(tableCellVerticalAlignment38);

            Paragraph paragraph38 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties38 = new ParagraphProperties();
            Justification justification38 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties38 = new ParagraphMarkRunProperties();
            RunFonts runFonts75 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize75 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript75 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties38.Append(runFonts75);
            paragraphMarkRunProperties38.Append(fontSize75);
            paragraphMarkRunProperties38.Append(fontSizeComplexScript75);

            paragraphProperties38.Append(justification38);
            paragraphProperties38.Append(paragraphMarkRunProperties38);

            Run run38 = new Run();

            RunProperties runProperties38 = new RunProperties();
            RunFonts runFonts76 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize76 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript76 = new FontSizeComplexScript() { Val = "28" };

            runProperties38.Append(runFonts76);
            runProperties38.Append(fontSize76);
            runProperties38.Append(fontSizeComplexScript76);
            Text text38 = new Text();
            text38.Text = Bybud6;

            run38.Append(runProperties38);
            run38.Append(text38);

            paragraph38.Append(paragraphProperties38);
            paragraph38.Append(run38);

            tableCell38.Append(tableCellProperties38);
            tableCell38.Append(paragraph38);

            TableCell tableCell39 = new TableCell();

            TableCellProperties tableCellProperties39 = new TableCellProperties();
            TableCellWidth tableCellWidth39 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading33 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment39 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties39.Append(tableCellWidth39);
            if (Shading6)
            {
                tableCellProperties39.Append(shading33);
            }
            tableCellProperties39.Append(tableCellVerticalAlignment39);

            Paragraph paragraph39 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties39 = new ParagraphProperties();
            Justification justification39 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties39 = new ParagraphMarkRunProperties();
            RunFonts runFonts77 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize77 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript77 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties39.Append(runFonts77);
            paragraphMarkRunProperties39.Append(fontSize77);
            paragraphMarkRunProperties39.Append(fontSizeComplexScript77);

            paragraphProperties39.Append(justification39);
            paragraphProperties39.Append(paragraphMarkRunProperties39);

            Run run39 = new Run();

            RunProperties runProperties39 = new RunProperties();
            RunFonts runFonts78 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize78 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript78 = new FontSizeComplexScript() { Val = "28" };

            runProperties39.Append(runFonts78);
            runProperties39.Append(fontSize78);
            runProperties39.Append(fontSizeComplexScript78);
            Text text39 = new Text();
            text39.Text = Fyspent6;

            run39.Append(runProperties39);
            run39.Append(text39);

            paragraph39.Append(paragraphProperties39);
            paragraph39.Append(run39);

            tableCell39.Append(tableCellProperties39);
            tableCell39.Append(paragraph39);

            TableCell tableCell40 = new TableCell();

            TableCellProperties tableCellProperties40 = new TableCellProperties();
            TableCellWidth tableCellWidth40 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading34 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment40 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties40.Append(tableCellWidth40);
            if (Shading6)
            {
                tableCellProperties40.Append(shading34);
            }
            tableCellProperties40.Append(tableCellVerticalAlignment40);

            Paragraph paragraph40 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties40 = new ParagraphProperties();
            Justification justification40 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties40 = new ParagraphMarkRunProperties();
            RunFonts runFonts79 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize79 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript79 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties40.Append(runFonts79);
            paragraphMarkRunProperties40.Append(fontSize79);
            paragraphMarkRunProperties40.Append(fontSizeComplexScript79);

            paragraphProperties40.Append(justification40);
            paragraphProperties40.Append(paragraphMarkRunProperties40);

            Run run40 = new Run();

            RunProperties runProperties40 = new RunProperties();
            RunFonts runFonts80 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize80 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript80 = new FontSizeComplexScript() { Val = "28" };

            runProperties40.Append(runFonts80);
            runProperties40.Append(fontSize80);
            runProperties40.Append(fontSizeComplexScript80);
            Text text40 = new Text();
            text40.Text = Cumbud6;

            run40.Append(runProperties40);
            run40.Append(text40);

            paragraph40.Append(paragraphProperties40);
            paragraph40.Append(run40);

            tableCell40.Append(tableCellProperties40);
            tableCell40.Append(paragraph40);

            TableCell tableCell41 = new TableCell();

            TableCellProperties tableCellProperties41 = new TableCellProperties();
            TableCellWidth tableCellWidth41 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading35 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment41 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties41.Append(tableCellWidth41);
            if (Shading6)
            {
                tableCellProperties41.Append(shading35);
            }
            tableCellProperties41.Append(tableCellVerticalAlignment41);

            Paragraph paragraph41 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties41 = new ParagraphProperties();
            Justification justification41 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties41 = new ParagraphMarkRunProperties();
            RunFonts runFonts81 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize81 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript81 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties41.Append(runFonts81);
            paragraphMarkRunProperties41.Append(fontSize81);
            paragraphMarkRunProperties41.Append(fontSizeComplexScript81);

            paragraphProperties41.Append(justification41);
            paragraphProperties41.Append(paragraphMarkRunProperties41);

            Run run41 = new Run();

            RunProperties runProperties41 = new RunProperties();
            RunFonts runFonts82 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize82 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript82 = new FontSizeComplexScript() { Val = "28" };

            runProperties41.Append(runFonts82);
            runProperties41.Append(fontSize82);
            runProperties41.Append(fontSizeComplexScript82);
            Text text41 = new Text();
            text41.Text = Cumspent6;

            run41.Append(runProperties41);
            run41.Append(text41);

            paragraph41.Append(paragraphProperties41);
            paragraph41.Append(run41);

            tableCell41.Append(tableCellProperties41);
            tableCell41.Append(paragraph41);

            TableCell tableCell42 = new TableCell();

            TableCellProperties tableCellProperties42 = new TableCellProperties();
            TableCellWidth tableCellWidth42 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading36 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment42 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties42.Append(tableCellWidth42);
            if (Shading6)
            {
                tableCellProperties42.Append(shading36);
            }
            tableCellProperties42.Append(tableCellVerticalAlignment42);

            Paragraph paragraph42 = new Paragraph() { RsidParagraphMarkRevision = "006F50BA", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties42 = new ParagraphProperties();
            Justification justification42 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties42 = new ParagraphMarkRunProperties();
            RunFonts runFonts83 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize83 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript83 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties42.Append(runFonts83);
            paragraphMarkRunProperties42.Append(fontSize83);
            paragraphMarkRunProperties42.Append(fontSizeComplexScript83);

            paragraphProperties42.Append(justification42);
            paragraphProperties42.Append(paragraphMarkRunProperties42);

            Run run42 = new Run();

            RunProperties runProperties42 = new RunProperties();
            RunFonts runFonts84 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            FontSize fontSize84 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript84 = new FontSizeComplexScript() { Val = "28" };

            runProperties42.Append(runFonts84);
            runProperties42.Append(fontSize84);
            runProperties42.Append(fontSizeComplexScript84);
            Text text42 = new Text();
            text42.Text = Cumbal6;

            run42.Append(runProperties42);
            run42.Append(text42);

            paragraph42.Append(paragraphProperties42);
            paragraph42.Append(run42);

            tableCell42.Append(tableCellProperties42);
            tableCell42.Append(paragraph42);

            tableRow7.Append(tableRowProperties7);
            tableRow7.Append(tableCell37);
            tableRow7.Append(tableCell38);
            tableRow7.Append(tableCell39);
            tableRow7.Append(tableCell40);
            tableRow7.Append(tableCell41);
            tableRow7.Append(tableCell42);

            TableRow tableRow8 = new TableRow() { RsidTableRowMarkRevision = "00767550", RsidTableRowAddition = "00767550", RsidTableRowProperties = "00767550" };

            TableRowProperties tableRowProperties8 = new TableRowProperties();
            TableRowHeight tableRowHeight8 = new TableRowHeight() { Val = (UInt32Value)432U };

            tableRowProperties8.Append(tableRowHeight8);

            TableCell tableCell43 = new TableCell();

            TableCellProperties tableCellProperties43 = new TableCellProperties();
            TableCellWidth tableCellWidth43 = new TableCellWidth() { Width = "1350", Type = TableWidthUnitValues.Dxa };
            Shading shading37 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment43 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties43.Append(tableCellWidth43);
            if (Shading7)
            {
                tableCellProperties43.Append(shading37);
            }
            tableCellProperties43.Append(tableCellVerticalAlignment43);

            Paragraph paragraph43 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties43 = new ParagraphProperties();
            Justification justification43 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties43 = new ParagraphMarkRunProperties();
            RunFonts runFonts85 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color1 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize85 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript85 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties43.Append(runFonts85);
            paragraphMarkRunProperties43.Append(color1);
            paragraphMarkRunProperties43.Append(fontSize85);
            paragraphMarkRunProperties43.Append(fontSizeComplexScript85);

            paragraphProperties43.Append(justification43);
            paragraphProperties43.Append(paragraphMarkRunProperties43);

            Run run43 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties43 = new RunProperties();
            RunFonts runFonts86 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color2 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize86 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript86 = new FontSizeComplexScript() { Val = "28" };

            runProperties43.Append(runFonts86);
            runProperties43.Append(color2);
            runProperties43.Append(fontSize86);
            runProperties43.Append(fontSizeComplexScript86);
            Text text43 = new Text();
            text43.Text = Fy7;

            run43.Append(runProperties43);
            run43.Append(text43);

            paragraph43.Append(paragraphProperties43);
            paragraph43.Append(run43);

            tableCell43.Append(tableCellProperties43);
            tableCell43.Append(paragraph43);

            TableCell tableCell44 = new TableCell();

            TableCellProperties tableCellProperties44 = new TableCellProperties();
            TableCellWidth tableCellWidth44 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading38 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment44 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties44.Append(tableCellWidth44);
            if (Shading7)
            {
                tableCellProperties44.Append(shading38);
            }
            tableCellProperties44.Append(tableCellVerticalAlignment44);

            Paragraph paragraph44 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties44 = new ParagraphProperties();
            Justification justification44 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties44 = new ParagraphMarkRunProperties();
            RunFonts runFonts87 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color3 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize87 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript87 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties44.Append(runFonts87);
            paragraphMarkRunProperties44.Append(color3);
            paragraphMarkRunProperties44.Append(fontSize87);
            paragraphMarkRunProperties44.Append(fontSizeComplexScript87);

            paragraphProperties44.Append(justification44);
            paragraphProperties44.Append(paragraphMarkRunProperties44);

            Run run44 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties44 = new RunProperties();
            RunFonts runFonts88 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color4 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize88 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript88 = new FontSizeComplexScript() { Val = "28" };

            runProperties44.Append(runFonts88);
            runProperties44.Append(color4);
            runProperties44.Append(fontSize88);
            runProperties44.Append(fontSizeComplexScript88);
            Text text44 = new Text();
            text44.Text = Bybud7;

            run44.Append(runProperties44);
            run44.Append(text44);

            paragraph44.Append(paragraphProperties44);
            paragraph44.Append(run44);

            tableCell44.Append(tableCellProperties44);
            tableCell44.Append(paragraph44);

            TableCell tableCell45 = new TableCell();

            TableCellProperties tableCellProperties45 = new TableCellProperties();
            TableCellWidth tableCellWidth45 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading39 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment45 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties45.Append(tableCellWidth45);
            if (Shading7)
            {
                tableCellProperties45.Append(shading39);
            }
            tableCellProperties45.Append(tableCellVerticalAlignment45);

            Paragraph paragraph45 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties45 = new ParagraphProperties();
            Justification justification45 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties45 = new ParagraphMarkRunProperties();
            RunFonts runFonts89 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color5 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize89 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript89 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties45.Append(runFonts89);
            paragraphMarkRunProperties45.Append(color5);
            paragraphMarkRunProperties45.Append(fontSize89);
            paragraphMarkRunProperties45.Append(fontSizeComplexScript89);

            paragraphProperties45.Append(justification45);
            paragraphProperties45.Append(paragraphMarkRunProperties45);

            Run run45 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties45 = new RunProperties();
            RunFonts runFonts90 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color6 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize90 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript90 = new FontSizeComplexScript() { Val = "28" };

            runProperties45.Append(runFonts90);
            runProperties45.Append(color6);
            runProperties45.Append(fontSize90);
            runProperties45.Append(fontSizeComplexScript90);
            Text text45 = new Text();
            text45.Text = Fyspent7;

            run45.Append(runProperties45);
            run45.Append(text45);

            paragraph45.Append(paragraphProperties45);
            paragraph45.Append(run45);

            tableCell45.Append(tableCellProperties45);
            tableCell45.Append(paragraph45);

            TableCell tableCell46 = new TableCell();

            TableCellProperties tableCellProperties46 = new TableCellProperties();
            TableCellWidth tableCellWidth46 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading40 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment46 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties46.Append(tableCellWidth46);
            if (Shading7)
            {
                tableCellProperties46.Append(shading40);
            }
            tableCellProperties46.Append(tableCellVerticalAlignment46);

            Paragraph paragraph46 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties46 = new ParagraphProperties();
            Justification justification46 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties46 = new ParagraphMarkRunProperties();
            RunFonts runFonts91 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color7 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize91 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript91 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties46.Append(runFonts91);
            paragraphMarkRunProperties46.Append(color7);
            paragraphMarkRunProperties46.Append(fontSize91);
            paragraphMarkRunProperties46.Append(fontSizeComplexScript91);

            paragraphProperties46.Append(justification46);
            paragraphProperties46.Append(paragraphMarkRunProperties46);

            Run run46 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties46 = new RunProperties();
            RunFonts runFonts92 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color8 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize92 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript92 = new FontSizeComplexScript() { Val = "28" };

            runProperties46.Append(runFonts92);
            runProperties46.Append(color8);
            runProperties46.Append(fontSize92);
            runProperties46.Append(fontSizeComplexScript92);
            Text text46 = new Text();
            text46.Text = Cumbud7;

            run46.Append(runProperties46);
            run46.Append(text46);

            paragraph46.Append(paragraphProperties46);
            paragraph46.Append(run46);

            tableCell46.Append(tableCellProperties46);
            tableCell46.Append(paragraph46);

            TableCell tableCell47 = new TableCell();

            TableCellProperties tableCellProperties47 = new TableCellProperties();
            TableCellWidth tableCellWidth47 = new TableCellWidth() { Width = "1900", Type = TableWidthUnitValues.Dxa };
            Shading shading41 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment47 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties47.Append(tableCellWidth47);
            if (Shading7)
            {
                tableCellProperties47.Append(shading41);
            }
            tableCellProperties47.Append(tableCellVerticalAlignment47);

            Paragraph paragraph47 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties47 = new ParagraphProperties();
            Justification justification47 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties47 = new ParagraphMarkRunProperties();
            RunFonts runFonts93 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color9 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize93 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript93 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties47.Append(runFonts93);
            paragraphMarkRunProperties47.Append(color9);
            paragraphMarkRunProperties47.Append(fontSize93);
            paragraphMarkRunProperties47.Append(fontSizeComplexScript93);

            paragraphProperties47.Append(justification47);
            paragraphProperties47.Append(paragraphMarkRunProperties47);

            Run run47 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties47 = new RunProperties();
            RunFonts runFonts94 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color10 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize94 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript94 = new FontSizeComplexScript() { Val = "28" };

            runProperties47.Append(runFonts94);
            runProperties47.Append(color10);
            runProperties47.Append(fontSize94);
            runProperties47.Append(fontSizeComplexScript94);
            Text text47 = new Text();
            text47.Text = Cumspent7;

            run47.Append(runProperties47);
            run47.Append(text47);

            paragraph47.Append(paragraphProperties47);
            paragraph47.Append(run47);

            tableCell47.Append(tableCellProperties47);
            tableCell47.Append(paragraph47);

            TableCell tableCell48 = new TableCell();

            TableCellProperties tableCellProperties48 = new TableCellProperties();
            TableCellWidth tableCellWidth48 = new TableCellWidth() { Width = "1850", Type = TableWidthUnitValues.Dxa };
            Shading shading42 = new Shading() { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "C5E0B3", ThemeFill = ThemeColorValues.Accent6, ThemeFillTint = "66" };
            TableCellVerticalAlignment tableCellVerticalAlignment48 = new TableCellVerticalAlignment() { Val = TableVerticalAlignmentValues.Bottom };

            tableCellProperties48.Append(tableCellWidth48);
            if (Shading7)
            {
                tableCellProperties48.Append(shading42);
            }
            tableCellProperties48.Append(tableCellVerticalAlignment48);

            Paragraph paragraph48 = new Paragraph() { RsidParagraphMarkRevision = "00767550", RsidParagraphAddition = "00767550", RsidParagraphProperties = "00767550", RsidRunAdditionDefault = "00767550" };

            ParagraphProperties paragraphProperties48 = new ParagraphProperties();
            Justification justification48 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties48 = new ParagraphMarkRunProperties();
            RunFonts runFonts95 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color11 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize95 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript95 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties48.Append(runFonts95);
            paragraphMarkRunProperties48.Append(color11);
            paragraphMarkRunProperties48.Append(fontSize95);
            paragraphMarkRunProperties48.Append(fontSizeComplexScript95);

            paragraphProperties48.Append(justification48);
            paragraphProperties48.Append(paragraphMarkRunProperties48);

            Run run48 = new Run() { RsidRunProperties = "00767550" };

            RunProperties runProperties48 = new RunProperties();
            RunFonts runFonts96 = new RunFonts() { Ascii = "Microsoft Sans Serif", HighAnsi = "Microsoft Sans Serif", ComplexScript = "Microsoft Sans Serif" };
            Color color12 = new Color() { Val = "000000", ThemeColor = ThemeColorValues.Text1 };
            FontSize fontSize96 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript96 = new FontSizeComplexScript() { Val = "28" };

            runProperties48.Append(runFonts96);
            runProperties48.Append(color12);
            runProperties48.Append(fontSize96);
            runProperties48.Append(fontSizeComplexScript96);
            Text text48 = new Text();
            text48.Text = Cumbal7;

            run48.Append(runProperties48);
            run48.Append(text48);

            paragraph48.Append(paragraphProperties48);
            paragraph48.Append(run48);

            tableCell48.Append(tableCellProperties48);
            tableCell48.Append(paragraph48);

            tableRow8.Append(tableRowProperties8);
            tableRow8.Append(tableCell43);
            tableRow8.Append(tableCell44);
            tableRow8.Append(tableCell45);
            tableRow8.Append(tableCell46);
            tableRow8.Append(tableCell47);
            tableRow8.Append(tableCell48);

            table1.Append(tableProperties1);
            table1.Append(tableGrid1);
            table1.Append(tableRow1);


            if (PBFiscalYr1 != null && PBFiscalYr1.Length > 3) { table1.Append(tableRow2); }
            if (PBFiscalYr2 != null && PBFiscalYr2.Length > 3) { table1.Append(tableRow3); }
            if (PBFiscalYr3 != null && PBFiscalYr3.Length > 3) { table1.Append(tableRow4); }
            if (PBFiscalYr4 != null && PBFiscalYr4.Length > 3) { table1.Append(tableRow5); }
            if (PBFiscalYr5 != null && PBFiscalYr5.Length > 3) { table1.Append(tableRow6); }
            if (PBFiscalYr6 != null && PBFiscalYr6.Length > 3) { table1.Append(tableRow7); }
            if (PBFiscalYr7 != null && PBFiscalYr7.Length > 3) { table1.Append(tableRow8); }

            Paragraph paragraph49 = new Paragraph() { RsidParagraphAddition = "00B53D27", RsidRunAdditionDefault = "00B53D27" };
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            paragraph49.Append(bookmarkStart1);
            paragraph49.Append(bookmarkEnd1);

            SectionProperties sectionProperties1 = new SectionProperties() { RsidR = "00B53D27", RsidSect = "006F50BA" };
            PageSize pageSize1 = new PageSize() { Width = (UInt32Value)12240U, Height = (UInt32Value)15840U };
            PageMargin pageMargin1 = new PageMargin() { Top = 720, Right = (UInt32Value)720U, Bottom = 720, Left = (UInt32Value)720U, Header = (UInt32Value)720U, Footer = (UInt32Value)720U, Gutter = (UInt32Value)0U };
            Columns columns1 = new Columns() { Space = "720" };
            DocGrid docGrid1 = new DocGrid() { LinePitch = 360 };

            sectionProperties1.Append(pageSize1);
            sectionProperties1.Append(pageMargin1);
            sectionProperties1.Append(columns1);
            sectionProperties1.Append(docGrid1);

            return table1;
        }

        public Table GenerateTable9()
        {
            DateTime pmdate1sched = new DateTime();        //, date1act;
            DateTime pmdate2sched = new DateTime();
            DateTime pmdate3sched = new DateTime();
            DateTime pmdate4sched = new DateTime();
            DateTime pmdate5sched = new DateTime();
            DateTime pmdate6sched = new DateTime();
            DateTime pmdate7sched = new DateTime();
            DateTime pmdate8sched = new DateTime();

            DateTime pmdate1act = new DateTime();
            DateTime pmdate2act = new DateTime();
            DateTime pmdate3act = new DateTime();
            DateTime pmdate4act = new DateTime();
            DateTime pmdate5act = new DateTime();
            DateTime pmdate6act = new DateTime();
            DateTime pmdate7act = new DateTime();
            DateTime pmdate8act = new DateTime();

            var formats = new[] { "D", "dd/MM/yyyy", "MM/yyyy", "MM/yy", "MM/dd/yyyy" };

           // DateTime tqtrend = new DateTime();
           // tqtrend = Convert.ToDateTime(quarterending);
            DateTime tqtrend = new DateTime();
            // tqtrend = Convert.ToDateTime(quarterending);
            if (DateTime.TryParse(quarterending, out tqtrend)) { }

            Table table1 = new Table();

            TableProperties tableProperties1 = new TableProperties();
            TableStyle tableStyle1 = new TableStyle() { Val = "TableGrid" };
            TableWidth tableWidth1 = new TableWidth() { Width = "10800", Type = TableWidthUnitValues.Dxa };
            TableIndentation tableIndentation1 = new TableIndentation() { Width = 85, Type = TableWidthUnitValues.Dxa };
            TableLook tableLook1 = new TableLook() { Val = "04A0", FirstRow = true, LastRow = false, FirstColumn = true, LastColumn = false, NoHorizontalBand = false, NoVerticalBand = true };

            tableProperties1.Append(tableStyle1);
            tableProperties1.Append(tableWidth1);
            tableProperties1.Append(tableIndentation1);
            tableProperties1.Append(tableLook1);

            TableGrid tableGrid1 = new TableGrid();
            GridColumn gridColumn1 = new GridColumn() { Width = "6210" };
            GridColumn gridColumn2 = new GridColumn() { Width = "1530" };
            GridColumn gridColumn3 = new GridColumn() { Width = "1530" };
            GridColumn gridColumn4 = new GridColumn() { Width = "1530" };

            tableGrid1.Append(gridColumn1);
            tableGrid1.Append(gridColumn2);
            tableGrid1.Append(gridColumn3);
            tableGrid1.Append(gridColumn4);

            TableRow tableRow1 = new TableRow() { RsidTableRowMarkRevision = "00CC2007", RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell1 = new TableCell();

            TableCellProperties tableCellProperties1 = new TableCellProperties();
            TableCellWidth tableCellWidth1 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties1.Append(tableCellWidth1);

            Paragraph paragraph2 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00CC2007" };

            ParagraphProperties paragraphProperties1 = new ParagraphProperties();
            Justification justification1 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties1 = new ParagraphMarkRunProperties();
            FontSize fontSize1 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript1 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties1.Append(fontSize1);
            paragraphMarkRunProperties1.Append(fontSizeComplexScript1);

            paragraphProperties1.Append(justification1);
            paragraphProperties1.Append(paragraphMarkRunProperties1);

            Run run1 = new Run() { RsidRunProperties = "00CC2007" };

            RunProperties runProperties1 = new RunProperties();
            FontSize fontSize2 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript2 = new FontSizeComplexScript() { Val = "28" };

            runProperties1.Append(fontSize2);
            runProperties1.Append(fontSizeComplexScript2);
            Text text1 = new Text();
            text1.Text = "Milestone Description";

            run1.Append(runProperties1);
            run1.Append(text1);

            paragraph2.Append(paragraphProperties1);
            paragraph2.Append(run1);

            tableCell1.Append(tableCellProperties1);
            tableCell1.Append(paragraph2);

            TableCell tableCell2 = new TableCell();

            TableCellProperties tableCellProperties2 = new TableCellProperties();
            TableCellWidth tableCellWidth2 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties2.Append(tableCellWidth2);

            Paragraph paragraph3 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00CC2007" };

            ParagraphProperties paragraphProperties2 = new ParagraphProperties();
            Justification justification2 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties2 = new ParagraphMarkRunProperties();
            FontSize fontSize3 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript3 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties2.Append(fontSize3);
            paragraphMarkRunProperties2.Append(fontSizeComplexScript3);

            paragraphProperties2.Append(justification2);
            paragraphProperties2.Append(paragraphMarkRunProperties2);

            Run run2 = new Run() { RsidRunProperties = "00CC2007" };

            RunProperties runProperties2 = new RunProperties();
            FontSize fontSize4 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript4 = new FontSizeComplexScript() { Val = "28" };

            runProperties2.Append(fontSize4);
            runProperties2.Append(fontSizeComplexScript4);
            Text text2 = new Text();
            text2.Text = "Planned Date";

            run2.Append(runProperties2);
            run2.Append(text2);

            paragraph3.Append(paragraphProperties2);
            paragraph3.Append(run2);

            tableCell2.Append(tableCellProperties2);
            tableCell2.Append(paragraph3);

            TableCell tableCell3 = new TableCell();

            TableCellProperties tableCellProperties3 = new TableCellProperties();
            TableCellWidth tableCellWidth3 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties3.Append(tableCellWidth3);

            Paragraph paragraph4 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00CC2007" };

            ParagraphProperties paragraphProperties3 = new ParagraphProperties();
            Justification justification3 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties3 = new ParagraphMarkRunProperties();
            FontSize fontSize5 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript5 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties3.Append(fontSize5);
            paragraphMarkRunProperties3.Append(fontSizeComplexScript5);

            paragraphProperties3.Append(justification3);
            paragraphProperties3.Append(paragraphMarkRunProperties3);

            Run run3 = new Run() { RsidRunProperties = "00CC2007" };

            RunProperties runProperties3 = new RunProperties();
            FontSize fontSize6 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript6 = new FontSizeComplexScript() { Val = "28" };

            runProperties3.Append(fontSize6);
            runProperties3.Append(fontSizeComplexScript6);
            Text text3 = new Text();
            text3.Text = "Complete?";

            run3.Append(runProperties3);
            run3.Append(text3);

            paragraph4.Append(paragraphProperties3);
            paragraph4.Append(run3);

            tableCell3.Append(tableCellProperties3);
            tableCell3.Append(paragraph4);

            TableCell tableCell4 = new TableCell();

            TableCellProperties tableCellProperties4 = new TableCellProperties();
            TableCellWidth tableCellWidth4 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties4.Append(tableCellWidth4);

            Paragraph paragraph5 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00CC2007" };

            ParagraphProperties paragraphProperties4 = new ParagraphProperties();
            Justification justification4 = new Justification() { Val = JustificationValues.Center };

            ParagraphMarkRunProperties paragraphMarkRunProperties4 = new ParagraphMarkRunProperties();
            FontSize fontSize7 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript7 = new FontSizeComplexScript() { Val = "28" };

            paragraphMarkRunProperties4.Append(fontSize7);
            paragraphMarkRunProperties4.Append(fontSizeComplexScript7);

            paragraphProperties4.Append(justification4);
            paragraphProperties4.Append(paragraphMarkRunProperties4);

            Run run4 = new Run() { RsidRunProperties = "00CC2007" };

            RunProperties runProperties4 = new RunProperties();
            FontSize fontSize8 = new FontSize() { Val = "28" };
            FontSizeComplexScript fontSizeComplexScript8 = new FontSizeComplexScript() { Val = "28" };

            runProperties4.Append(fontSize8);
            runProperties4.Append(fontSizeComplexScript8);
            Text text4 = new Text();
            text4.Text = "Actual Date";

            run4.Append(runProperties4);
            run4.Append(text4);

            paragraph5.Append(paragraphProperties4);
            paragraph5.Append(run4);

            tableCell4.Append(tableCellProperties4);
            tableCell4.Append(paragraph5);

            tableRow1.Append(tableCell1);
            tableRow1.Append(tableCell2);
            tableRow1.Append(tableCell3);
            tableRow1.Append(tableCell4);

            TableRow tableRow2 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell5 = new TableCell();

            TableCellProperties tableCellProperties5 = new TableCellProperties();
            TableCellWidth tableCellWidth5 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties5.Append(tableCellWidth5);

            Paragraph paragraph6 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties5 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties5 = new ParagraphMarkRunProperties();
            Bold bold1 = new Bold() { Val = false };
            FontSize fontSize9 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript9 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties5.Append(bold1);
            paragraphMarkRunProperties5.Append(fontSize9);
            paragraphMarkRunProperties5.Append(fontSizeComplexScript9);

            paragraphProperties5.Append(paragraphMarkRunProperties5);

            Run run5 = new Run();

            RunProperties runProperties5 = new RunProperties();
            Bold bold2 = new Bold() { Val = false };
            FontSize fontSize10 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript10 = new FontSizeComplexScript() { Val = "24" };

            runProperties5.Append(bold2);
            runProperties5.Append(fontSize10);
            runProperties5.Append(fontSizeComplexScript10);
            Text text5 = new Text();
            text5.Text = PMDescription1; //"1";

            run5.Append(runProperties5);
            run5.Append(text5);

            paragraph6.Append(paragraphProperties5);
            paragraph6.Append(run5);

            tableCell5.Append(tableCellProperties5);
            tableCell5.Append(paragraph6);

            TableCell tableCell6 = new TableCell();

            TableCellProperties tableCellProperties6 = new TableCellProperties();
            TableCellWidth tableCellWidth6 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties6.Append(tableCellWidth6);

            Paragraph paragraph7 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties6 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties6 = new ParagraphMarkRunProperties();
            Bold bold3 = new Bold() { Val = false };
            FontSize fontSize11 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript11 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties6.Append(bold3);
            paragraphMarkRunProperties6.Append(fontSize11);
            paragraphMarkRunProperties6.Append(fontSizeComplexScript11);

            paragraphProperties6.Append(paragraphMarkRunProperties6);

            Run run6 = new Run();

            RunProperties runProperties6 = new RunProperties();
            Bold bold4 = new Bold() { Val = false };
            FontSize fontSize12 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript12 = new FontSizeComplexScript() { Val = "24" };

            runProperties6.Append(bold4);
            runProperties6.Append(fontSize12);
            runProperties6.Append(fontSizeComplexScript12);
            Text text6 = new Text();
            text6.Text = PMScheduledDate1; //"2";

            run6.Append(runProperties6);
            run6.Append(text6);

            paragraph7.Append(paragraphProperties6);
            paragraph7.Append(run6);

            tableCell6.Append(tableCellProperties6);
            tableCell6.Append(paragraph7);

            TableCell tableCell7 = new TableCell();

            TableCellProperties tableCellProperties7 = new TableCellProperties();
            TableCellWidth tableCellWidth7 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties7.Append(tableCellWidth7);

            Paragraph paragraph8 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties7 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties7 = new ParagraphMarkRunProperties();
            Bold bold5 = new Bold() { Val = false };
            FontSize fontSize13 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript13 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties7.Append(bold5);
            paragraphMarkRunProperties7.Append(fontSize13);
            paragraphMarkRunProperties7.Append(fontSizeComplexScript13);

            paragraphProperties7.Append(paragraphMarkRunProperties7);

            Run run7 = new Run();

            RunProperties runProperties7 = new RunProperties();
            Bold bold6 = new Bold() { Val = false };
            FontSize fontSize14 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript14 = new FontSizeComplexScript() { Val = "24" };

            runProperties7.Append(bold6);
            runProperties7.Append(fontSize14);
            runProperties7.Append(fontSizeComplexScript14);
            Text text7 = new Text();
            text7.Text = PMCompleted1; //"3";

            run7.Append(runProperties7);
            run7.Append(text7);

            paragraph8.Append(paragraphProperties7);
            paragraph8.Append(run7);

            tableCell7.Append(tableCellProperties7);
            tableCell7.Append(paragraph8);

            TableCell tableCell8 = new TableCell();

            TableCellProperties tableCellProperties8 = new TableCellProperties();
            TableCellWidth tableCellWidth8 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties8.Append(tableCellWidth8);

            Paragraph paragraph9 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties8 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties8 = new ParagraphMarkRunProperties();
            Bold bold7 = new Bold() { Val = false };
            Color color1 = new Color() { Val = "FFFFFF" };
            FontSize fontSize15 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript15 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties8.Append(bold7);
            paragraphMarkRunProperties8.Append(color1);
            paragraphMarkRunProperties8.Append(fontSize15);
            paragraphMarkRunProperties8.Append(fontSizeComplexScript15);

            paragraphProperties8.Append(paragraphMarkRunProperties8);

            Run run8 = new Run();

            RunProperties runProperties8 = new RunProperties();
            Bold bold8 = new Bold() { Val = false };
            // Color color2 = new Color() { Val = MilestoneisLate1 }; //"Green" }; // "FFFFFF" };
            FontSize fontSize16 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript16 = new FontSizeComplexScript() { Val = "24" };

            runProperties8.Append(bold8);
            //runProperties8.Append(color2);
            runProperties8.Append(fontSize16);
            runProperties8.Append(fontSizeComplexScript16);
            Text text8 = new Text();
            Text pmtext1 = new Text();

            if (PMActualDate1 != null && PMActualDate1.Length > 6)

            {
                var PMActD1 = PMActualDate1;

                switch (PMActualDate1)
                {
                    case "Spring":
                        PMActD1.Replace("Spring", "March 1");
                        break;
                    case "Fall":
                        PMActD1.Replace("Fall", "September 1");
                        break;
                    case "Summer":
                        PMActD1.Replace("Summer", "June 1");
                        break;
                    case "Winter":
                        PMActD1.Replace("Winter", "December 1");
                        break;

                    default:
                        break;
                }

                if (DateTime.TryParseExact(PMActD1, formats, CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out pmdate1act)) ;
                else
                {
                    Console.WriteLine("time parse error");
                }

            }
            if (PMScheduledDate1 != null && PMScheduledDate1.Length > 6)
            {
                var PMSchD1 = PMScheduledDate1;
                if (PMSchD1.Contains("Spring"))
                {
                    PMSchD1 = PMSchD1.Replace("Spring", "1 March");
                }
                if (PMSchD1.Contains("Fall"))
                {
                    PMSchD1 = PMSchD1.Replace("Fall", "1 September");
                }
                if (PMSchD1.Contains("Summer"))
                {
                    PMSchD1 = PMSchD1.Replace("Summer", "1 June");
                }
                if (PMSchD1.Contains("Winter"))
                {
                    PMSchD1 = PMSchD1.Replace("Winter", "1 December");
                }

                pmdate1sched = Convert.ToDateTime(PMSchD1, CultureInfo.InvariantCulture).Date;
                Console.WriteLine(pmdate1sched);

                // pmdate1sched = Convert.ToDateTime(PMScheduledDate1);
            }

            if (PMCompleted1.Contains("Yes"))
            {
                pmtext1.Text = PMActualDate1;
                MilestoneisLate1 = "Black";
            }
            else
            {
                int pmres1 = DateTime.Compare(tqtrend, pmdate1sched);
                if (pmres1 > 0) { pmtext1.Text = "Overdue"; MilestoneisLate1 = "Black"; }
                else { pmtext1.Text = PMActualDate1; MilestoneisLate1 = "Black"; }

            }
            text8 = pmtext1; //PMActualDate1; //"4";
            Color color2 = new Color() { Val = MilestoneisLate1 };
            runProperties8.Append(color2);

            run8.Append(runProperties8);
            run8.Append(text8);

            paragraph9.Append(paragraphProperties8);
            paragraph9.Append(run8);

            tableCell8.Append(tableCellProperties8);
            tableCell8.Append(paragraph9);

            tableRow2.Append(tableCell5);
            tableRow2.Append(tableCell6);
            tableRow2.Append(tableCell7);
            tableRow2.Append(tableCell8);

            TableRow tableRow3 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };
            TableCell tableCell9 = new TableCell();
            TableCellProperties tableCellProperties9 = new TableCellProperties();
            TableCellWidth tableCellWidth9 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties9.Append(tableCellWidth9);

            Paragraph paragraph10 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties9 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties9 = new ParagraphMarkRunProperties();
            Bold bold9 = new Bold() { Val = false };
            FontSize fontSize17 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript17 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties9.Append(bold9);
            paragraphMarkRunProperties9.Append(fontSize17);
            paragraphMarkRunProperties9.Append(fontSizeComplexScript17);

            paragraphProperties9.Append(paragraphMarkRunProperties9);

            Run run9 = new Run();

            RunProperties runProperties9 = new RunProperties();
            Bold bold10 = new Bold() { Val = false };
            FontSize fontSize18 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript18 = new FontSizeComplexScript() { Val = "24" };

            runProperties9.Append(bold10);
            runProperties9.Append(fontSize18);
            runProperties9.Append(fontSizeComplexScript18);
            Text text9 = new Text();
            text9.Text = PMDescription2; //"5";

            run9.Append(runProperties9);
            run9.Append(text9);

            paragraph10.Append(paragraphProperties9);
            paragraph10.Append(run9);

            tableCell9.Append(tableCellProperties9);
            tableCell9.Append(paragraph10);

            TableCell tableCell10 = new TableCell();

            TableCellProperties tableCellProperties10 = new TableCellProperties();
            TableCellWidth tableCellWidth10 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties10.Append(tableCellWidth10);

            Paragraph paragraph11 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties10 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties10 = new ParagraphMarkRunProperties();
            Bold bold11 = new Bold() { Val = false };
            FontSize fontSize19 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript19 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties10.Append(bold11);
            paragraphMarkRunProperties10.Append(fontSize19);
            paragraphMarkRunProperties10.Append(fontSizeComplexScript19);

            paragraphProperties10.Append(paragraphMarkRunProperties10);

            Run run10 = new Run();

            RunProperties runProperties10 = new RunProperties();
            Bold bold12 = new Bold() { Val = false };
            FontSize fontSize20 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript20 = new FontSizeComplexScript() { Val = "24" };

            runProperties10.Append(bold12);
            runProperties10.Append(fontSize20);
            runProperties10.Append(fontSizeComplexScript20);
            Text text10 = new Text();
            text10.Text = PMScheduledDate2; //"6";

            run10.Append(runProperties10);
            run10.Append(text10);

            paragraph11.Append(paragraphProperties10);
            paragraph11.Append(run10);

            tableCell10.Append(tableCellProperties10);
            tableCell10.Append(paragraph11);

            TableCell tableCell11 = new TableCell();

            TableCellProperties tableCellProperties11 = new TableCellProperties();
            TableCellWidth tableCellWidth11 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties11.Append(tableCellWidth11);

            Paragraph paragraph12 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties11 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties11 = new ParagraphMarkRunProperties();
            Bold bold13 = new Bold() { Val = false };
            FontSize fontSize21 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript21 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties11.Append(bold13);
            paragraphMarkRunProperties11.Append(fontSize21);
            paragraphMarkRunProperties11.Append(fontSizeComplexScript21);

            paragraphProperties11.Append(paragraphMarkRunProperties11);

            Run run11 = new Run();

            RunProperties runProperties11 = new RunProperties();
            Bold bold14 = new Bold() { Val = false };
            FontSize fontSize22 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript22 = new FontSizeComplexScript() { Val = "24" };

            runProperties11.Append(bold14);
            runProperties11.Append(fontSize22);
            runProperties11.Append(fontSizeComplexScript22);
            Text text11 = new Text();
            text11.Text = PMCompleted2; //"7";

            run11.Append(runProperties11);
            run11.Append(text11);

            paragraph12.Append(paragraphProperties11);
            paragraph12.Append(run11);

            tableCell11.Append(tableCellProperties11);
            tableCell11.Append(paragraph12);

            TableCell tableCell12 = new TableCell();

            TableCellProperties tableCellProperties12 = new TableCellProperties();
            TableCellWidth tableCellWidth12 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties12.Append(tableCellWidth12);

            Paragraph paragraph13 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties12 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties12 = new ParagraphMarkRunProperties();
            Bold bold15 = new Bold() { Val = false };
            Color color3 = new Color() { Val = "Black" };
            FontSize fontSize23 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript23 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties12.Append(bold15);
            paragraphMarkRunProperties12.Append(color3);
            paragraphMarkRunProperties12.Append(fontSize23);
            paragraphMarkRunProperties12.Append(fontSizeComplexScript23);

            paragraphProperties12.Append(paragraphMarkRunProperties12);

            Run run12 = new Run();

            RunProperties runProperties12 = new RunProperties();
            Bold bold16 = new Bold() { Val = false };
            // Color color4 = new Color() { Val = MilestoneisLate2 }; //"FFFFFF" };
            FontSize fontSize24 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript24 = new FontSizeComplexScript() { Val = "24" };

            runProperties12.Append(bold16);
            //runProperties12.Append(color4);
            runProperties12.Append(fontSize24);
            runProperties12.Append(fontSizeComplexScript24);
            Text text12 = new Text();

            Text pmtext2 = new Text();

            if (PMActualDate2 != null && PMActualDate2.Length > 6)
            { pmdate2act = Convert.ToDateTime(PMActualDate2); }
            //else { }

            if (PMScheduledDate2 != null && PMScheduledDate2.Length > 6)
            { pmdate2sched = Convert.ToDateTime(PMScheduledDate2); }

            if (PMCompleted2.Contains("Yes"))
            {
                pmtext2.Text = PMActualDate2;
                MilestoneisLate2 = "Black";
            }
            else
            {
                int pmres2 = DateTime.Compare(tqtrend, pmdate2sched);
                if (pmres2 > 0) { pmtext2.Text = "Overdue"; MilestoneisLate2 = "Black"; }
                else { pmtext2.Text = PMActualDate2; MilestoneisLate2 = "Black"; }

            }
            text12 = pmtext2; //PMActualDate2; //"4";
            Color color4 = new Color() { Val = MilestoneisLate2 }; //"FFFFFF" };
            runProperties12.Append(color4);


            //   text12.Text = PMActualDate2; //"8";

            run12.Append(runProperties12);
            run12.Append(text12);

            paragraph13.Append(paragraphProperties12);
            paragraph13.Append(run12);

            tableCell12.Append(tableCellProperties12);
            tableCell12.Append(paragraph13);

            tableRow3.Append(tableCell9);
            tableRow3.Append(tableCell10);
            tableRow3.Append(tableCell11);
            tableRow3.Append(tableCell12);

            TableRow tableRow4 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell13 = new TableCell();

            TableCellProperties tableCellProperties13 = new TableCellProperties();
            TableCellWidth tableCellWidth13 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties13.Append(tableCellWidth13);

            Paragraph paragraph14 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties13 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties13 = new ParagraphMarkRunProperties();
            Bold bold17 = new Bold() { Val = false };
            FontSize fontSize25 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript25 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties13.Append(bold17);
            paragraphMarkRunProperties13.Append(fontSize25);
            paragraphMarkRunProperties13.Append(fontSizeComplexScript25);

            paragraphProperties13.Append(paragraphMarkRunProperties13);

            Run run13 = new Run();

            RunProperties runProperties13 = new RunProperties();
            Bold bold18 = new Bold() { Val = false };
            FontSize fontSize26 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript26 = new FontSizeComplexScript() { Val = "24" };

            runProperties13.Append(bold18);
            runProperties13.Append(fontSize26);
            runProperties13.Append(fontSizeComplexScript26);
            Text text13 = new Text();
            text13.Text = PMDescription3; //"9";

            run13.Append(runProperties13);
            run13.Append(text13);

            paragraph14.Append(paragraphProperties13);
            paragraph14.Append(run13);

            tableCell13.Append(tableCellProperties13);
            tableCell13.Append(paragraph14);

            TableCell tableCell14 = new TableCell();

            TableCellProperties tableCellProperties14 = new TableCellProperties();
            TableCellWidth tableCellWidth14 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties14.Append(tableCellWidth14);

            Paragraph paragraph15 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties14 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties14 = new ParagraphMarkRunProperties();
            Bold bold19 = new Bold() { Val = false };
            FontSize fontSize27 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript27 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties14.Append(bold19);
            paragraphMarkRunProperties14.Append(fontSize27);
            paragraphMarkRunProperties14.Append(fontSizeComplexScript27);

            paragraphProperties14.Append(paragraphMarkRunProperties14);

            Run run14 = new Run();

            RunProperties runProperties14 = new RunProperties();
            Bold bold20 = new Bold() { Val = false };
            FontSize fontSize28 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript28 = new FontSizeComplexScript() { Val = "24" };

            runProperties14.Append(bold20);
            runProperties14.Append(fontSize28);
            runProperties14.Append(fontSizeComplexScript28);
            Text text14 = new Text();
            text14.Text = PMScheduledDate3; //"10";

            run14.Append(runProperties14);
            run14.Append(text14);

            paragraph15.Append(paragraphProperties14);
            paragraph15.Append(run14);

            tableCell14.Append(tableCellProperties14);
            tableCell14.Append(paragraph15);

            TableCell tableCell15 = new TableCell();

            TableCellProperties tableCellProperties15 = new TableCellProperties();
            TableCellWidth tableCellWidth15 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties15.Append(tableCellWidth15);

            Paragraph paragraph16 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties15 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties15 = new ParagraphMarkRunProperties();
            Bold bold21 = new Bold() { Val = false };
            FontSize fontSize29 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript29 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties15.Append(bold21);
            paragraphMarkRunProperties15.Append(fontSize29);
            paragraphMarkRunProperties15.Append(fontSizeComplexScript29);

            paragraphProperties15.Append(paragraphMarkRunProperties15);

            Run run15 = new Run();

            RunProperties runProperties15 = new RunProperties();
            Bold bold22 = new Bold() { Val = false };
            FontSize fontSize30 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript30 = new FontSizeComplexScript() { Val = "24" };

            runProperties15.Append(bold22);
            runProperties15.Append(fontSize30);
            runProperties15.Append(fontSizeComplexScript30);
            Text text15 = new Text();
            text15.Text = PMCompleted3; //"11";

            run15.Append(runProperties15);
            run15.Append(text15);

            paragraph16.Append(paragraphProperties15);
            paragraph16.Append(run15);

            tableCell15.Append(tableCellProperties15);
            tableCell15.Append(paragraph16);

            TableCell tableCell16 = new TableCell();

            TableCellProperties tableCellProperties16 = new TableCellProperties();
            TableCellWidth tableCellWidth16 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties16.Append(tableCellWidth16);

            Paragraph paragraph17 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties16 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties16 = new ParagraphMarkRunProperties();
            Bold bold23 = new Bold() { Val = false };
            Color color5 = new Color() { Val = "FFFFFF" };
            FontSize fontSize31 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript31 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties16.Append(bold23);
            paragraphMarkRunProperties16.Append(color5);
            paragraphMarkRunProperties16.Append(fontSize31);
            paragraphMarkRunProperties16.Append(fontSizeComplexScript31);

            paragraphProperties16.Append(paragraphMarkRunProperties16);

            Run run16 = new Run();

            RunProperties runProperties16 = new RunProperties();
            Bold bold24 = new Bold() { Val = false };
            // Color color6 = new Color() { Val = "FFFFFF" }; //MilestoneisLate3 };//"FFFFFF" };
            FontSize fontSize32 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript32 = new FontSizeComplexScript() { Val = "24" };

            runProperties16.Append(bold24);

            runProperties16.Append(fontSize32);
            runProperties16.Append(fontSizeComplexScript32);
            Text text16 = new Text();


            Text pmtext3 = new Text();

            if (PMActualDate3 != null && PMActualDate3.Length > 6)
            { pmdate3act = Convert.ToDateTime(PMActualDate3); }
            //else { }

            if (PMScheduledDate3 != null && PMScheduledDate3.Length > 6)
            { pmdate3sched = Convert.ToDateTime(PMScheduledDate3); }

            if (PMCompleted3.Contains("Yes"))
            {
                pmtext3.Text = PMActualDate3;
                MilestoneisLate3 = "Black";

            }
            else
            {
                int pmres3 = DateTime.Compare(tqtrend, pmdate3sched);
                if (pmres3 > 0) { pmtext3.Text = "Overdue"; MilestoneisLate3 = "Black"; }
                else { pmtext3.Text = PMActualDate3; MilestoneisLate3 = "Black"; }

            }

            //  text8 = pmtext3; //PMActualDate2; //"4";
            Color color6 = new Color() { Val = MilestoneisLate3 }; //"FFFFFF" };
            runProperties16.Append(color6);

            //    text12.Text = PMActualDate2; //"8";

            text16 = pmtext3; //"12";

            run16.Append(runProperties16);
            run16.Append(text16);

            paragraph17.Append(paragraphProperties16);
            paragraph17.Append(run16);

            tableCell16.Append(tableCellProperties16);
            tableCell16.Append(paragraph17);

            tableRow4.Append(tableCell13);
            tableRow4.Append(tableCell14);
            tableRow4.Append(tableCell15);
            tableRow4.Append(tableCell16);

            TableRow tableRow5 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell17 = new TableCell();

            TableCellProperties tableCellProperties17 = new TableCellProperties();
            TableCellWidth tableCellWidth17 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties17.Append(tableCellWidth17);

            Paragraph paragraph18 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties17 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties17 = new ParagraphMarkRunProperties();
            Bold bold25 = new Bold() { Val = false };
            FontSize fontSize33 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript33 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties17.Append(bold25);
            paragraphMarkRunProperties17.Append(fontSize33);
            paragraphMarkRunProperties17.Append(fontSizeComplexScript33);

            paragraphProperties17.Append(paragraphMarkRunProperties17);

            Run run17 = new Run();

            RunProperties runProperties17 = new RunProperties();
            Bold bold26 = new Bold() { Val = false };
            FontSize fontSize34 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript34 = new FontSizeComplexScript() { Val = "24" };

            runProperties17.Append(bold26);
            runProperties17.Append(fontSize34);
            runProperties17.Append(fontSizeComplexScript34);
            Text text17 = new Text();
            text17.Text = PMDescription4; //"13";

            run17.Append(runProperties17);
            run17.Append(text17);

            paragraph18.Append(paragraphProperties17);
            paragraph18.Append(run17);

            tableCell17.Append(tableCellProperties17);
            tableCell17.Append(paragraph18);

            TableCell tableCell18 = new TableCell();

            TableCellProperties tableCellProperties18 = new TableCellProperties();
            TableCellWidth tableCellWidth18 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties18.Append(tableCellWidth18);

            Paragraph paragraph19 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties18 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties18 = new ParagraphMarkRunProperties();
            Bold bold27 = new Bold() { Val = false };
            FontSize fontSize35 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript35 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties18.Append(bold27);
            paragraphMarkRunProperties18.Append(fontSize35);
            paragraphMarkRunProperties18.Append(fontSizeComplexScript35);

            paragraphProperties18.Append(paragraphMarkRunProperties18);

            Run run18 = new Run();

            RunProperties runProperties18 = new RunProperties();
            Bold bold28 = new Bold() { Val = false };
            FontSize fontSize36 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript36 = new FontSizeComplexScript() { Val = "24" };

            runProperties18.Append(bold28);
            runProperties18.Append(fontSize36);
            runProperties18.Append(fontSizeComplexScript36);
            Text text18 = new Text();
            text18.Text = PMScheduledDate4; //"14";

            run18.Append(runProperties18);
            run18.Append(text18);

            paragraph19.Append(paragraphProperties18);
            paragraph19.Append(run18);

            tableCell18.Append(tableCellProperties18);
            tableCell18.Append(paragraph19);

            TableCell tableCell19 = new TableCell();

            TableCellProperties tableCellProperties19 = new TableCellProperties();
            TableCellWidth tableCellWidth19 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties19.Append(tableCellWidth19);

            Paragraph paragraph20 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties19 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties19 = new ParagraphMarkRunProperties();
            Bold bold29 = new Bold() { Val = false };
            FontSize fontSize37 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript37 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties19.Append(bold29);
            paragraphMarkRunProperties19.Append(fontSize37);
            paragraphMarkRunProperties19.Append(fontSizeComplexScript37);

            paragraphProperties19.Append(paragraphMarkRunProperties19);

            Run run19 = new Run();

            RunProperties runProperties19 = new RunProperties();
            Bold bold30 = new Bold() { Val = false };
            FontSize fontSize38 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript38 = new FontSizeComplexScript() { Val = "24" };

            runProperties19.Append(bold30);
            runProperties19.Append(fontSize38);
            runProperties19.Append(fontSizeComplexScript38);
            Text text19 = new Text();
            text19.Text = PMCompleted4; //"15";

            run19.Append(runProperties19);
            run19.Append(text19);

            paragraph20.Append(paragraphProperties19);
            paragraph20.Append(run19);

            tableCell19.Append(tableCellProperties19);
            tableCell19.Append(paragraph20);

            TableCell tableCell20 = new TableCell();

            TableCellProperties tableCellProperties20 = new TableCellProperties();
            TableCellWidth tableCellWidth20 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties20.Append(tableCellWidth20);

            Paragraph paragraph21 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties20 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties20 = new ParagraphMarkRunProperties();
            Bold bold31 = new Bold() { Val = false };
            Color color7 = new Color() { Val = "FFFFFF" };
            FontSize fontSize39 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript39 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties20.Append(bold31);
            paragraphMarkRunProperties20.Append(color7);
            paragraphMarkRunProperties20.Append(fontSize39);
            paragraphMarkRunProperties20.Append(fontSizeComplexScript39);

            paragraphProperties20.Append(paragraphMarkRunProperties20);

            Run run20 = new Run();

            RunProperties runProperties20 = new RunProperties();
            Bold bold32 = new Bold() { Val = false };

            FontSize fontSize40 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript40 = new FontSizeComplexScript() { Val = "24" };

            runProperties20.Append(bold32);

            runProperties20.Append(fontSize40);
            runProperties20.Append(fontSizeComplexScript40);
            Text text20 = new Text();
            Text pmtext4 = new Text();

            if (PMActualDate4 != null && PMActualDate4.Length > 6)
            { pmdate4act = Convert.ToDateTime(PMActualDate4); }
            //else { }

            if (PMScheduledDate4 != null && PMScheduledDate4.Length > 6)
            { pmdate4sched = Convert.ToDateTime(PMScheduledDate4); }

            if (PMCompleted4.Contains("Yes"))
            {
                pmtext4.Text = PMActualDate4;
                MilestoneisLate4 = "Black";

            }
            else
            {
                int pmres4 = DateTime.Compare(tqtrend, pmdate4sched);
                if (pmres4 > 0) { pmtext4.Text = "Overdue"; MilestoneisLate4 = "Black"; }
                else { pmtext4.Text = PMActualDate4; MilestoneisLate4 = "Black"; }

            }

            //  text8 = pmtext3; //PMActualDate2; //"4";
            text20 = pmtext4; //"12";

            //text20.Text = PMActualDate4; //"16";ppppppppppppppppppppppp

            Color color8 = new Color() { Val = MilestoneisLate4 }; //"FFFFFF" };
            runProperties20.Append(color8);
            run20.Append(runProperties20);
            run20.Append(text20);

            paragraph21.Append(paragraphProperties20);
            paragraph21.Append(run20);

            tableCell20.Append(tableCellProperties20);
            tableCell20.Append(paragraph21);

            tableRow5.Append(tableCell17);
            tableRow5.Append(tableCell18);
            tableRow5.Append(tableCell19);
            tableRow5.Append(tableCell20);

            TableRow tableRow6 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell21 = new TableCell();

            TableCellProperties tableCellProperties21 = new TableCellProperties();
            TableCellWidth tableCellWidth21 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties21.Append(tableCellWidth21);

            Paragraph paragraph22 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties21 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties21 = new ParagraphMarkRunProperties();
            Bold bold33 = new Bold() { Val = false };
            FontSize fontSize41 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript41 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties21.Append(bold33);
            paragraphMarkRunProperties21.Append(fontSize41);
            paragraphMarkRunProperties21.Append(fontSizeComplexScript41);
            paragraphProperties21.Append(paragraphMarkRunProperties21);

            Run run21 = new Run();

            RunProperties runProperties21 = new RunProperties();
            Bold bold34 = new Bold() { Val = false };
            FontSize fontSize42 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript42 = new FontSizeComplexScript() { Val = "24" };

            runProperties21.Append(bold34);
            runProperties21.Append(fontSize42);
            runProperties21.Append(fontSizeComplexScript42);
            Text text21 = new Text();
            text21.Text = PMDescription5; //"17";
            run21.Append(runProperties21);
            run21.Append(text21);

            paragraph22.Append(paragraphProperties21);
            paragraph22.Append(run21);

            tableCell21.Append(tableCellProperties21);
            tableCell21.Append(paragraph22);

            TableCell tableCell22 = new TableCell();

            TableCellProperties tableCellProperties22 = new TableCellProperties();
            TableCellWidth tableCellWidth22 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties22.Append(tableCellWidth22);

            Paragraph paragraph23 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };
            ParagraphProperties paragraphProperties22 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties22 = new ParagraphMarkRunProperties();
            Bold bold35 = new Bold() { Val = false };
            FontSize fontSize43 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript43 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties22.Append(bold35);
            paragraphMarkRunProperties22.Append(fontSize43);
            paragraphMarkRunProperties22.Append(fontSizeComplexScript43);

            paragraphProperties22.Append(paragraphMarkRunProperties22);

            Run run22 = new Run();

            RunProperties runProperties22 = new RunProperties();
            Bold bold36 = new Bold() { Val = false };
            FontSize fontSize44 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript44 = new FontSizeComplexScript() { Val = "24" };

            runProperties22.Append(bold36);
            runProperties22.Append(fontSize44);
            runProperties22.Append(fontSizeComplexScript44);
            Text text22 = new Text();
            text22.Text = PMScheduledDate5; //"18";

            run22.Append(runProperties22);
            run22.Append(text22);

            paragraph23.Append(paragraphProperties22);
            paragraph23.Append(run22);

            tableCell22.Append(tableCellProperties22);
            tableCell22.Append(paragraph23);

            TableCell tableCell23 = new TableCell();

            TableCellProperties tableCellProperties23 = new TableCellProperties();
            TableCellWidth tableCellWidth23 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties23.Append(tableCellWidth23);

            Paragraph paragraph24 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties23 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties23 = new ParagraphMarkRunProperties();
            Bold bold37 = new Bold() { Val = false };
            FontSize fontSize45 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript45 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties23.Append(bold37);
            paragraphMarkRunProperties23.Append(fontSize45);
            paragraphMarkRunProperties23.Append(fontSizeComplexScript45);

            paragraphProperties23.Append(paragraphMarkRunProperties23);

            Run run23 = new Run();

            RunProperties runProperties23 = new RunProperties();
            Bold bold38 = new Bold() { Val = false };
            FontSize fontSize46 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript46 = new FontSizeComplexScript() { Val = "24" };

            runProperties23.Append(bold38);
            runProperties23.Append(fontSize46);
            runProperties23.Append(fontSizeComplexScript46);
            Text text23 = new Text();
            text23.Text = PMCompleted5; //"19";

            run23.Append(runProperties23);
            run23.Append(text23);

            paragraph24.Append(paragraphProperties23);
            paragraph24.Append(run23);

            tableCell23.Append(tableCellProperties23);
            tableCell23.Append(paragraph24);

            TableCell tableCell24 = new TableCell();

            TableCellProperties tableCellProperties24 = new TableCellProperties();
            TableCellWidth tableCellWidth24 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties24.Append(tableCellWidth24);

            Paragraph paragraph25 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };
            ParagraphProperties paragraphProperties24 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties24 = new ParagraphMarkRunProperties();
            Bold bold39 = new Bold() { Val = false };
            Color color9 = new Color() { Val = "FFFFFF" };
            FontSize fontSize47 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript47 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties24.Append(bold39);
            paragraphMarkRunProperties24.Append(color9);
            paragraphMarkRunProperties24.Append(fontSize47);
            paragraphMarkRunProperties24.Append(fontSizeComplexScript47);

            paragraphProperties24.Append(paragraphMarkRunProperties24);

            Run run24 = new Run();

            RunProperties runProperties24 = new RunProperties();
            Bold bold40 = new Bold() { Val = false };

            FontSize fontSize48 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript48 = new FontSizeComplexScript() { Val = "24" };

            runProperties24.Append(bold40);

            runProperties24.Append(fontSize48);
            runProperties24.Append(fontSizeComplexScript48);
            Text text24 = new Text();

            Text pmtext5 = new Text();

            if (PMActualDate5 != null && PMActualDate5.Length > 6)
            { pmdate5act = Convert.ToDateTime(PMActualDate5); }
            //else { }

            if (PMScheduledDate5 != null && PMScheduledDate5.Length > 6)
            { pmdate5sched = Convert.ToDateTime(PMScheduledDate5); }

            if (PMCompleted5.Contains("Yes"))
            {
                pmtext5.Text = PMActualDate5;
                MilestoneisLate5 = "Black";
            }
            else
            {
                int pmres5 = DateTime.Compare(tqtrend, pmdate5sched);
                if (pmres5 > 0) { pmtext5.Text = "Overdue"; MilestoneisLate5 = "Black"; }
                else { pmtext5.Text = PMActualDate5; MilestoneisLate5 = "Black"; }

            }

            Color color10 = new Color() { Val = MilestoneisLate5 }; //"FFFFFF" };
                                                                    //  text8 = pmtext3; //PMActualDate2; //"4";

            runProperties24.Append(color10);
            text24 = pmtext5;   //PMActualDate5; //"20";
            run24.Append(runProperties24);
            run24.Append(text24);

            paragraph25.Append(paragraphProperties24);
            paragraph25.Append(run24);

            tableCell24.Append(tableCellProperties24);
            tableCell24.Append(paragraph25);

            tableRow6.Append(tableCell21);
            tableRow6.Append(tableCell22);
            tableRow6.Append(tableCell23);
            tableRow6.Append(tableCell24);

            TableRow tableRow7 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell25 = new TableCell();

            TableCellProperties tableCellProperties25 = new TableCellProperties();
            TableCellWidth tableCellWidth25 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties25.Append(tableCellWidth25);

            Paragraph paragraph26 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties25 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties25 = new ParagraphMarkRunProperties();
            Bold bold41 = new Bold() { Val = false };
            FontSize fontSize49 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript49 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties25.Append(bold41);
            paragraphMarkRunProperties25.Append(fontSize49);
            paragraphMarkRunProperties25.Append(fontSizeComplexScript49);

            paragraphProperties25.Append(paragraphMarkRunProperties25);

            Run run25 = new Run();

            RunProperties runProperties25 = new RunProperties();
            Bold bold42 = new Bold() { Val = false };
            FontSize fontSize50 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript50 = new FontSizeComplexScript() { Val = "24" };

            runProperties25.Append(bold42);
            runProperties25.Append(fontSize50);
            runProperties25.Append(fontSizeComplexScript50);
            Text text25 = new Text();
            text25.Text = PMDescription6; //"21";

            run25.Append(runProperties25);
            run25.Append(text25);

            paragraph26.Append(paragraphProperties25);
            paragraph26.Append(run25);

            tableCell25.Append(tableCellProperties25);
            tableCell25.Append(paragraph26);

            TableCell tableCell26 = new TableCell();

            TableCellProperties tableCellProperties26 = new TableCellProperties();
            TableCellWidth tableCellWidth26 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties26.Append(tableCellWidth26);

            Paragraph paragraph27 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties26 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties26 = new ParagraphMarkRunProperties();
            Bold bold43 = new Bold() { Val = false };
            FontSize fontSize51 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript51 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties26.Append(bold43);
            paragraphMarkRunProperties26.Append(fontSize51);
            paragraphMarkRunProperties26.Append(fontSizeComplexScript51);

            paragraphProperties26.Append(paragraphMarkRunProperties26);

            Run run26 = new Run();

            RunProperties runProperties26 = new RunProperties();
            Bold bold44 = new Bold() { Val = false };
            FontSize fontSize52 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript52 = new FontSizeComplexScript() { Val = "24" };

            runProperties26.Append(bold44);
            runProperties26.Append(fontSize52);
            runProperties26.Append(fontSizeComplexScript52);
            Text text26 = new Text();
            text26.Text = PMScheduledDate6; //"22";

            run26.Append(runProperties26);
            run26.Append(text26);

            paragraph27.Append(paragraphProperties26);
            paragraph27.Append(run26);

            tableCell26.Append(tableCellProperties26);
            tableCell26.Append(paragraph27);

            TableCell tableCell27 = new TableCell();

            TableCellProperties tableCellProperties27 = new TableCellProperties();
            TableCellWidth tableCellWidth27 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties27.Append(tableCellWidth27);

            Paragraph paragraph28 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties27 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties27 = new ParagraphMarkRunProperties();
            Bold bold45 = new Bold() { Val = false };
            FontSize fontSize53 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript53 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties27.Append(bold45);
            paragraphMarkRunProperties27.Append(fontSize53);
            paragraphMarkRunProperties27.Append(fontSizeComplexScript53);

            paragraphProperties27.Append(paragraphMarkRunProperties27);

            Run run27 = new Run();

            RunProperties runProperties27 = new RunProperties();
            Bold bold46 = new Bold() { Val = false };
            FontSize fontSize54 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript54 = new FontSizeComplexScript() { Val = "24" };

            runProperties27.Append(bold46);
            runProperties27.Append(fontSize54);
            runProperties27.Append(fontSizeComplexScript54);
            Text text27 = new Text();
            text27.Text = PMCompleted6; //"23";

            run27.Append(runProperties27);
            run27.Append(text27);

            paragraph28.Append(paragraphProperties27);
            paragraph28.Append(run27);

            tableCell27.Append(tableCellProperties27);
            tableCell27.Append(paragraph28);

            TableCell tableCell28 = new TableCell();

            TableCellProperties tableCellProperties28 = new TableCellProperties();
            TableCellWidth tableCellWidth28 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties28.Append(tableCellWidth28);

            Paragraph paragraph29 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties28 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties28 = new ParagraphMarkRunProperties();
            Bold bold47 = new Bold() { Val = false };
            Color color11 = new Color() { Val = "FFFFFF" };
            FontSize fontSize55 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript55 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties28.Append(bold47);
            paragraphMarkRunProperties28.Append(color11);
            paragraphMarkRunProperties28.Append(fontSize55);
            paragraphMarkRunProperties28.Append(fontSizeComplexScript55);

            paragraphProperties28.Append(paragraphMarkRunProperties28);

            Run run28 = new Run();

            RunProperties runProperties28 = new RunProperties();
            Bold bold48 = new Bold() { Val = false };

            FontSize fontSize56 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript56 = new FontSizeComplexScript() { Val = "24" };

            runProperties28.Append(bold48);

            runProperties28.Append(fontSize56);
            runProperties28.Append(fontSizeComplexScript56);
            Text text28 = new Text();

            Text pmtext6 = new Text();

            if (PMActualDate6 != null && PMActualDate6.Length > 6)
            { pmdate6act = Convert.ToDateTime(PMActualDate6); }
            //else { }

            if (PMScheduledDate6 != null && PMScheduledDate6.Length > 6)
            { pmdate6sched = Convert.ToDateTime(PMScheduledDate6); }

            if (PMCompleted6.Contains("Yes"))
            {
                pmtext6.Text = PMActualDate6;
                MilestoneisLate6 = "Black";

            }
            else
            {
                int pmres6 = DateTime.Compare(tqtrend, pmdate6sched);
                if (pmres6 > 0) { pmtext6.Text = "Overdue"; MilestoneisLate6 = "Black"; }
                else { pmtext6.Text = PMActualDate6; MilestoneisLate6 = "Black"; }

            }

            Color color12 = new Color() { Val = MilestoneisLate6 }; //"FFFFFF" };
            runProperties28.Append(color12);

            text28 = pmtext6; // PMActualDate6; //"24";

            run28.Append(runProperties28);
            run28.Append(text28);

            paragraph29.Append(paragraphProperties28);
            paragraph29.Append(run28);

            tableCell28.Append(tableCellProperties28);
            tableCell28.Append(paragraph29);

            tableRow7.Append(tableCell25);
            tableRow7.Append(tableCell26);
            tableRow7.Append(tableCell27);
            tableRow7.Append(tableCell28);

            TableRow tableRow8 = new TableRow() { RsidTableRowAddition = "00CC2007", RsidTableRowProperties = "00CC2007" };

            TableCell tableCell29 = new TableCell();

            TableCellProperties tableCellProperties29 = new TableCellProperties();
            TableCellWidth tableCellWidth29 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties29.Append(tableCellWidth29);

            Paragraph paragraph30 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties29 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties29 = new ParagraphMarkRunProperties();
            Bold bold49 = new Bold() { Val = false };
            FontSize fontSize57 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript57 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties29.Append(bold49);
            paragraphMarkRunProperties29.Append(fontSize57);
            paragraphMarkRunProperties29.Append(fontSizeComplexScript57);

            paragraphProperties29.Append(paragraphMarkRunProperties29);

            Run run29 = new Run();

            RunProperties runProperties29 = new RunProperties();
            Bold bold50 = new Bold() { Val = false };
            FontSize fontSize58 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript58 = new FontSizeComplexScript() { Val = "24" };

            runProperties29.Append(bold50);
            runProperties29.Append(fontSize58);
            runProperties29.Append(fontSizeComplexScript58);
            Text text29 = new Text();
            text29.Text = PMDescription7;//"25";

            run29.Append(runProperties29);
            run29.Append(text29);

            paragraph30.Append(paragraphProperties29);
            paragraph30.Append(run29);

            tableCell29.Append(tableCellProperties29);
            tableCell29.Append(paragraph30);

            TableCell tableCell30 = new TableCell();

            TableCellProperties tableCellProperties30 = new TableCellProperties();
            TableCellWidth tableCellWidth30 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties30.Append(tableCellWidth30);

            Paragraph paragraph31 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties30 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties30 = new ParagraphMarkRunProperties();
            Bold bold51 = new Bold() { Val = false };
            FontSize fontSize59 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript59 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties30.Append(bold51);
            paragraphMarkRunProperties30.Append(fontSize59);
            paragraphMarkRunProperties30.Append(fontSizeComplexScript59);

            paragraphProperties30.Append(paragraphMarkRunProperties30);

            Run run30 = new Run();

            RunProperties runProperties30 = new RunProperties();
            Bold bold52 = new Bold() { Val = false };
            FontSize fontSize60 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript60 = new FontSizeComplexScript() { Val = "24" };

            runProperties30.Append(bold52);
            runProperties30.Append(fontSize60);
            runProperties30.Append(fontSizeComplexScript60);
            Text text30 = new Text();
            text30.Text = PMScheduledDate7; //"26";

            run30.Append(runProperties30);
            run30.Append(text30);

            paragraph31.Append(paragraphProperties30);
            paragraph31.Append(run30);

            tableCell30.Append(tableCellProperties30);
            tableCell30.Append(paragraph31);

            TableCell tableCell31 = new TableCell();

            TableCellProperties tableCellProperties31 = new TableCellProperties();
            TableCellWidth tableCellWidth31 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties31.Append(tableCellWidth31);

            Paragraph paragraph32 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties31 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties31 = new ParagraphMarkRunProperties();
            Bold bold53 = new Bold() { Val = false };
            FontSize fontSize61 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript61 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties31.Append(bold53);
            paragraphMarkRunProperties31.Append(fontSize61);
            paragraphMarkRunProperties31.Append(fontSizeComplexScript61);

            paragraphProperties31.Append(paragraphMarkRunProperties31);

            Run run31 = new Run();

            RunProperties runProperties31 = new RunProperties();
            Bold bold54 = new Bold() { Val = false };
            FontSize fontSize62 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript62 = new FontSizeComplexScript() { Val = "24" };

            runProperties31.Append(bold54);
            runProperties31.Append(fontSize62);
            runProperties31.Append(fontSizeComplexScript62);
            Text text31 = new Text();
            text31.Text = PMCompleted7; //"27";

            run31.Append(runProperties31);
            run31.Append(text31);

            paragraph32.Append(paragraphProperties31);
            paragraph32.Append(run31);

            tableCell31.Append(tableCellProperties31);
            tableCell31.Append(paragraph32);

            TableCell tableCell32 = new TableCell();

            TableCellProperties tableCellProperties32 = new TableCellProperties();
            TableCellWidth tableCellWidth32 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties32.Append(tableCellWidth32);

            Paragraph paragraph33 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00FD4B5B" };

            ParagraphProperties paragraphProperties32 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties32 = new ParagraphMarkRunProperties();
            Bold bold55 = new Bold() { Val = false };
            Color color13 = new Color() { Val = "FFFFFF" };
            FontSize fontSize63 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript63 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties32.Append(bold55);
            paragraphMarkRunProperties32.Append(color13);
            paragraphMarkRunProperties32.Append(fontSize63);
            paragraphMarkRunProperties32.Append(fontSizeComplexScript63);

            paragraphProperties32.Append(paragraphMarkRunProperties32);

            Run run32 = new Run();

            RunProperties runProperties32 = new RunProperties();
            Bold bold56 = new Bold() { Val = false };

            FontSize fontSize64 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript64 = new FontSizeComplexScript() { Val = "24" };

            runProperties32.Append(bold56);

            runProperties32.Append(fontSize64);
            runProperties32.Append(fontSizeComplexScript64);
            Text text32 = new Text();


            Text pmtext7 = new Text();


            if (PMActualDate7 != null && PMActualDate7.Length > 7)
            { pmdate7act = Convert.ToDateTime(PMActualDate7); }
            //else { }

            if (PMScheduledDate7 != null && PMScheduledDate7.Length > 7)
            { pmdate7sched = Convert.ToDateTime(PMScheduledDate7); }

            if (PMCompleted7.Contains("Yes"))
            {
                pmtext7.Text = PMActualDate7;
                MilestoneisLate7 = "Black";

            }
            else
            {
                int pmres7 = DateTime.Compare(tqtrend, pmdate7sched);
                if (pmres7 > 0) { pmtext7.Text = "Overdue"; MilestoneisLate7 = "Black"; }
                else { pmtext7.Text = PMActualDate7; MilestoneisLate7 = "Black"; }

            }

            Color color14 = new Color() { Val = MilestoneisLate7 }; //"FFFFFF" };
            runProperties32.Append(color14);

            text32 = pmtext7; //.Text = PMActualDate7; //"28";

            run32.Append(runProperties32);
            run32.Append(text32);
            //BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            //BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };
            paragraph33.Append(paragraphProperties32);
            paragraph33.Append(run32);
            //paragraph33.Append(bookmarkStart1);
            //paragraph33.Append(bookmarkEnd1);

            tableCell32.Append(tableCellProperties32);
            tableCell32.Append(paragraph33);

            tableRow8.Append(tableCell29);
            tableRow8.Append(tableCell30);
            tableRow8.Append(tableCell31);
            tableRow8.Append(tableCell32);

            TableRow tableRow9 = new TableRow() { RsidTableRowAddition = "00E67290", RsidTableRowProperties = "00CC2007" };
            TableCell tableCell33 = new TableCell();

            TableCellProperties tableCellProperties33 = new TableCellProperties();
            TableCellWidth tableCellWidth33 = new TableCellWidth() { Width = "6210", Type = TableWidthUnitValues.Dxa };

            tableCellProperties33.Append(tableCellWidth33);

            Paragraph paragraph34 = new Paragraph() { RsidParagraphAddition = "00E67290", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00E67290" };

            ParagraphProperties paragraphProperties33 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties33 = new ParagraphMarkRunProperties();
            Bold bold57 = new Bold() { Val = false };
            FontSize fontSize65 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript65 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties33.Append(bold57);
            paragraphMarkRunProperties33.Append(fontSize65);
            paragraphMarkRunProperties33.Append(fontSizeComplexScript65);

            paragraphProperties33.Append(paragraphMarkRunProperties33);

            Run run33 = new Run();

            RunProperties runProperties33 = new RunProperties();
            Bold bold58 = new Bold() { Val = false };
            FontSize fontSize66 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript66 = new FontSizeComplexScript() { Val = "24" };

            runProperties33.Append(bold58);
            runProperties33.Append(fontSize66);
            runProperties33.Append(fontSizeComplexScript66);
            Text text33 = new Text();
            text33.Text = PMDescription8; //"29";

            run33.Append(runProperties33);
            run33.Append(text33);

            paragraph34.Append(paragraphProperties33);
            paragraph34.Append(run33);

            tableCell33.Append(tableCellProperties33);
            tableCell33.Append(paragraph34);

            TableCell tableCell34 = new TableCell();

            TableCellProperties tableCellProperties34 = new TableCellProperties();
            TableCellWidth tableCellWidth34 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties34.Append(tableCellWidth34);

            Paragraph paragraph35 = new Paragraph() { RsidParagraphAddition = "00E67290", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00E67290" };

            ParagraphProperties paragraphProperties34 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties34 = new ParagraphMarkRunProperties();
            Bold bold59 = new Bold() { Val = false };
            FontSize fontSize67 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript67 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties34.Append(bold59);
            paragraphMarkRunProperties34.Append(fontSize67);
            paragraphMarkRunProperties34.Append(fontSizeComplexScript67);

            paragraphProperties34.Append(paragraphMarkRunProperties34);

            Run run34 = new Run();

            RunProperties runProperties34 = new RunProperties();
            Bold bold60 = new Bold() { Val = false };
            FontSize fontSize68 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript68 = new FontSizeComplexScript() { Val = "24" };

            runProperties34.Append(bold60);
            runProperties34.Append(fontSize68);
            runProperties34.Append(fontSizeComplexScript68);
            Text text34 = new Text();
            text34.Text = PMScheduledDate8; //"30";

            run34.Append(runProperties34);
            run34.Append(text34);

            paragraph35.Append(paragraphProperties34);
            paragraph35.Append(run34);

            tableCell34.Append(tableCellProperties34);
            tableCell34.Append(paragraph35);

            TableCell tableCell35 = new TableCell();

            TableCellProperties tableCellProperties35 = new TableCellProperties();
            TableCellWidth tableCellWidth35 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties35.Append(tableCellWidth35);

            Paragraph paragraph36 = new Paragraph() { RsidParagraphAddition = "00E67290", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00E67290" };

            ParagraphProperties paragraphProperties35 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties35 = new ParagraphMarkRunProperties();
            Bold bold61 = new Bold() { Val = false };
            FontSize fontSize69 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript69 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties35.Append(bold61);
            paragraphMarkRunProperties35.Append(fontSize69);
            paragraphMarkRunProperties35.Append(fontSizeComplexScript69);

            paragraphProperties35.Append(paragraphMarkRunProperties35);

            Run run35 = new Run();

            RunProperties runProperties35 = new RunProperties();
            Bold bold62 = new Bold() { Val = false };
            FontSize fontSize70 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript70 = new FontSizeComplexScript() { Val = "24" };

            runProperties35.Append(bold62);
            runProperties35.Append(fontSize70);
            runProperties35.Append(fontSizeComplexScript70);
            Text text35 = new Text();
            text35.Text = PMCompleted8; // "31";

            run35.Append(runProperties35);
            run35.Append(text35);

            paragraph36.Append(paragraphProperties35);
            paragraph36.Append(run35);

            tableCell35.Append(tableCellProperties35);
            tableCell35.Append(paragraph36);

            TableCell tableCell36 = new TableCell();

            TableCellProperties tableCellProperties36 = new TableCellProperties();
            TableCellWidth tableCellWidth36 = new TableCellWidth() { Width = "1530", Type = TableWidthUnitValues.Dxa };

            tableCellProperties36.Append(tableCellWidth36);

            Paragraph paragraph37 = new Paragraph() { RsidParagraphAddition = "00E67290", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00E67290" };

            ParagraphProperties paragraphProperties36 = new ParagraphProperties();

            ParagraphMarkRunProperties paragraphMarkRunProperties36 = new ParagraphMarkRunProperties();
            Bold bold63 = new Bold() { Val = false };
            Color color15 = new Color() { Val = "FFFFFF" };
            FontSize fontSize71 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript71 = new FontSizeComplexScript() { Val = "24" };

            paragraphMarkRunProperties36.Append(bold63);
            paragraphMarkRunProperties36.Append(color15);
            paragraphMarkRunProperties36.Append(fontSize71);
            paragraphMarkRunProperties36.Append(fontSizeComplexScript71);

            paragraphProperties36.Append(paragraphMarkRunProperties36);

            Run run36 = new Run();

            RunProperties runProperties36 = new RunProperties();
            Bold bold64 = new Bold() { Val = false };

            FontSize fontSize72 = new FontSize() { Val = "24" };
            FontSizeComplexScript fontSizeComplexScript72 = new FontSizeComplexScript() { Val = "24" };

            runProperties36.Append(bold64);

            runProperties36.Append(fontSize72);
            runProperties36.Append(fontSizeComplexScript72);
            Text text36 = new Text();
            Text pmtext8 = new Text();

            if (PMActualDate8 != null && PMActualDate8.Length > 8)
            { pmdate8act = Convert.ToDateTime(PMActualDate8); }
            //else { }

            if (PMScheduledDate8 != null && PMScheduledDate8.Length > 8)
            { pmdate8sched = Convert.ToDateTime(PMScheduledDate8); }

            if (PMCompleted8.Contains("Yes"))
            {
                pmtext8.Text = PMActualDate8;
                MilestoneisLate8 = "Black";
            }
            else
            {
                int pmres8 = DateTime.Compare(tqtrend, pmdate8sched);
                if (pmres8 > 0) { pmtext8.Text = "Overdue"; MilestoneisLate8 = "Black"; }
                else { pmtext8.Text = PMActualDate8; MilestoneisLate8 = "Black"; }

            }

            Color color16 = new Color() { Val = MilestoneisLate8 }; //"FFFFFF" };
            runProperties36.Append(color16);

            text36 = pmtext8; //"32";

            run36.Append(runProperties36);
            run36.Append(text36);
            BookmarkStart bookmarkStart1 = new BookmarkStart() { Name = "_GoBack", Id = "0" };
            BookmarkEnd bookmarkEnd1 = new BookmarkEnd() { Id = "0" };

            paragraph37.Append(paragraphProperties36);
            paragraph37.Append(run36);
            paragraph37.Append(bookmarkStart1);
            paragraph37.Append(bookmarkEnd1);

            tableCell36.Append(tableCellProperties36);
            tableCell36.Append(paragraph37);

            tableRow9.Append(tableCell33);
            tableRow9.Append(tableCell34);
            tableRow9.Append(tableCell35);
            tableRow9.Append(tableCell36);

            table1.Append(tableProperties1);
            table1.Append(tableGrid1);
            table1.Append(tableRow1);
            //we always append the main part, but only add the row if it has data
            if (PMDescription1 != null && PMDescription1.Length > 6) { table1.Append(tableRow2); }
            if (PMDescription2 != null && PMDescription2.Length > 6) { table1.Append(tableRow3); }
            if (PMDescription3 != null && PMDescription3.Length > 6) { table1.Append(tableRow4); }
            if (PMDescription4 != null && PMDescription4.Length > 6) { table1.Append(tableRow5); }
            if (PMDescription5 != null && PMDescription5.Length > 6) { table1.Append(tableRow6); }
            if (PMDescription6 != null && PMDescription6.Length > 6) { table1.Append(tableRow7); }
            if (PMDescription7 != null && PMDescription7.Length > 6) { table1.Append(tableRow8); }
            if (PMDescription8 != null && PMDescription8.Length > 6) { table1.Append(tableRow9); }


            Paragraph paragraph38 = new Paragraph() { RsidParagraphMarkRevision = "00CC2007", RsidParagraphAddition = "00CC2007", RsidParagraphProperties = "00CC2007", RsidRunAdditionDefault = "00CC2007" };

            SectionProperties sectionProperties1 = new SectionProperties() { RsidRPr = "00CC2007", RsidR = "00CC2007", RsidSect = "00CC2007" };
            PageSize pageSize1 = new PageSize() { Width = (UInt32Value)12240U, Height = (UInt32Value)15840U };
            PageMargin pageMargin1 = new PageMargin() { Top = 720, Right = (UInt32Value)720U, Bottom = 720, Left = (UInt32Value)720U, Header = (UInt32Value)720U, Footer = (UInt32Value)720U, Gutter = (UInt32Value)0U };
            Columns columns1 = new Columns() { Space = "720" };
            DocGrid docGrid1 = new DocGrid() { LinePitch = 492 };

            sectionProperties1.Append(pageSize1);
            sectionProperties1.Append(pageMargin1);
            sectionProperties1.Append(columns1);
            sectionProperties1.Append(docGrid1);

            return table1;
        }

        public string ConvToDollar(decimal d)
        {
            string value = string.Format("{0:C}", d);
            return value;
        }
    }

    /// <summary>Fields of the MVC ProjReportAs model that the generator reads.</summary>
    internal sealed class ProjReportAs
    {
        public int ID { get; set; }
        public string QtrEnding { get; set; }
        public string ExplforTasksBehindSch { get; set; }
        public string ProjectMilestonesAccompl { get; set; }
        public string WorkAccomplishedandProblsEnc { get; set; }
        public string ProjNumber { get; set; }
        public string ProjName { get; set; }
        public string ProjType { get; set; }
        public string ProjEntity { get; set; }
        public string DateApproved { get; set; }
        public string StartDate { get; set; }
        public string SchEndDate { get; set; }
        public string ActualEndDate { get; set; }
        public string CurrentStatus { get; set; }
        public string NameSACchair { get; set; }
        public string NameSACemail { get; set; }
        public string NamePI { get; set; }
        public string BilledthisQtr { get; set; }
        public string DateLastChanged { get; set; }
        public string TimeElapsed { get; set; }
        public string WorkAccomplished { get; set; }
        public string MoneySpent { get; set; }
        public string ProjectOverdue { get; set; }
        public string FinalReportFlag { get; set; }
        public string amtSpentP { get; set; }
        public string totalBudgetP { get; set; }
        public string amtRemainP { get; set; }
        public double amtSpentPB { get; set; }
        public double totalBudgetPB { get; set; }
        public double amtRemaining { get; set; }
    }
}
