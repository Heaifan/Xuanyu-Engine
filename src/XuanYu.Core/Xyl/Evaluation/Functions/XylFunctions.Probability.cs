namespace XuanYu.Core.Xyl;
internal static partial class XylFunctions
{
    private static double Normal(double x,double mean,double sigma,int mode,int pos)
    {
        if(sigma<=0) throw new XylException("正态分布标准差必须大于零。",pos);
        if(mode==3) { if(x<=0||x>=1) throw new XylException("正态分位数概率必须严格介于零和一之间。",pos); return mean+sigma*InverseNormal(x); }
        double z=(x-mean)/sigma;
        if(mode==0) return Math.Exp(-.5*z*z)/(sigma*Math.Sqrt(2*Math.PI));
        double cdf=NormalCdf(z); return mode==1?cdf:1-cdf;
    }
    private static double NormalCdf(double z)
    {
        if (z == 0) return 0.5;
        double t=1/(1+.2316419*Math.Abs(z)),d=.3989422804014327*Math.Exp(-z*z/2);
        double tail=d*t*(.319381530+t*(-.356563782+t*(1.781477937+t*(-1.821255978+t*1.330274429))));
        return z>=0?1-tail:tail;
    }
    private static double InverseNormal(double p)
    {
        double[] a=[-39.6968302866538,220.946098424521,-275.928510446969,138.357751867269,-30.6647980661472,2.50662827745924],b=[-54.4760987982241,161.585836858041,-155.698979859887,66.8013118877197,-13.2806815528857],c=[-.00778489400243029,-.322396458041136,-2.40075827716184,-2.54973253934373,4.37466414146497,2.93816398269878],d=[.00778469570904146,.32246712907004,2.445134137143,3.75440866190742];
        double q,r;
        if(p<.02425){q=Math.Sqrt(-2*Math.Log(p));return (((((c[0]*q+c[1])*q+c[2])*q+c[3])*q+c[4])*q+c[5])/((((d[0]*q+d[1])*q+d[2])*q+d[3])*q+1);}
        if(p>.97575){q=Math.Sqrt(-2*Math.Log(1-p));return -(((((c[0]*q+c[1])*q+c[2])*q+c[3])*q+c[4])*q+c[5])/((((d[0]*q+d[1])*q+d[2])*q+d[3])*q+1);}
        q=p-.5;r=q*q;return (((((a[0]*r+a[1])*r+a[2])*r+a[3])*r+a[4])*r+a[5])*q/(((((b[0]*r+b[1])*r+b[2])*r+b[3])*r+b[4])*r+1);
    }
    private static double Binomial(double k,double n,double p,bool cdf,int pos)
    {
        RequireCount(n,pos); if(k!=Math.Truncate(k)||p<0||p>1) throw new XylException("二项分布要求整数 k，且概率 p 位于 [0,1]。",pos);
        if(k<0)return 0; if(k>=n&&cdf)return 1; if(k>n)return 0;
        if(p==0)return cdf?1:(k==0?1:0); if(p==1)return cdf?(k>=n?1:0):(k==n?1:0);
        double term=Math.Pow(1-p,n),sum=term;
        for(int i=1;i<=k;i++){term*=((n-i+1)/i)*(p/(1-p));sum+=term;}
        return cdf?Math.Min(1,sum):term;
    }
    private static double Poisson(double k,double lambda,bool cdf,int pos)
    {
        RequireCount(k,pos);if(lambda<0)throw new XylException("泊松分布参数 lambda 不能小于零。",pos);
        if(lambda==0)return cdf||k==0?1:0;if(k>100000)return cdf?1:0;
        double term=Math.Exp(-lambda),sum=term;for(int i=1;i<=k;i++){term*=lambda/i;sum+=term;}
        return cdf?Math.Min(1,sum):term;
    }
}
